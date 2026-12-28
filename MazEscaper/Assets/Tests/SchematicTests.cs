using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Skrytka rzemieślnika i schematy (GDD 4.10, 7.4): wybór jednego z dwóch, dodatkowe ulepszenie, własne części.
    public class SchematicTests
    {
        private const string Stash = "stash_schematic";
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState DayState(IRandom random = null, GameContent content = null, params string[] parts)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(), content: content, labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Storehouse.Stone.AddResource(20);
            foreach (string part in parts)
                state.Parts.Add(part);
            return state;
        }

        private static void Learn(GameState state, SchematicKind kind, string id)
        {
            state.Schematics.Add(new Schematic(kind, id));
        }

        // Ekipa 0 i 1 stoi przed Skrytką w dniu wymarszu.
        private static Expedition AtStash(GameState state)
        {
            state.Phase = Phase.Evening;
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(Stash, command.Expedition.PendingEvent.Definition.Id);
            return command.Expedition;
        }

        // ---------- skrytka ----------

        [Test]
        public void Stash_OffersOneItemAndOnePart_ItemCanBeMade()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                GameState state = DayState(new SeededRandom(seed));
                var offers = SchematicSystem.RollOffers(state);
                CollectionAssert.AreEquivalent(new[] { SchematicKind.Item, SchematicKind.Part }, offers.Select(o => o.Kind));
                EquipmentDefinition item = state.Content.FindEquipment(offers.Single(o => o.Kind == SchematicKind.Item).Id);
                CollectionAssert.IsSubsetOf(item.RecipePartIds, state.PartKinds);
            }
        }

        [Test]
        public void Stash_ChosenSchematic_KnownAfterReturn_OtherOneIsNot()
        {
            GameState state = DayState(content: TestHelpers.WoundContent(Stash));
            Expedition expedition = AtStash(state);
            Schematic first = expedition.PendingEvent.Schematics[0];
            Schematic second = expedition.PendingEvent.Schematics[1];

            new ResolveExpeditionEventCommand(expedition.Id, "quick2", null, 0).Execute(state);
            Assert.IsEmpty(state.Schematics, "schemat trafia do osady dopiero z ekipa");
            CollectionAssert.DoesNotContain(SchematicRules.Available(state), second);
            StringAssert.Contains(SchematicRules.Name(state.Content, second), expedition.Events[0].Outcome);
            StringAssert.DoesNotContain("{", expedition.Events[0].Outcome);
            Assert.IsFalse(state.EventLog.Entries.Any(entry => entry.Text.Contains("{")));

            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { second }, state.Schematics);
            CollectionAssert.AreEqual(new[] { second }, expedition.Result.Schematics);
            CollectionAssert.Contains(SchematicRules.Available(state), first);
        }

        [Test]
        public void Stash_CalmSearch_CostsTimeInsteadOfStress()
        {
            GameState state = DayState(content: TestHelpers.WoundContent(Stash));
            Expedition expedition = AtStash(state);
            int time = expedition.TimeSpent;
            int stress = state.Residents[0].Stress + state.Residents[1].Stress;

            new ResolveExpeditionEventCommand(expedition.Id, "calm1").Execute(state);

            Assert.AreEqual(time + 1, expedition.TimeSpent);
            Assert.AreEqual(stress, state.Residents[0].Stress + state.Residents[1].Stress);
            Assert.AreEqual(1, expedition.SchematicFinds.Count);
        }

        [Test]
        public void Stash_NotFound_WhenNothingLeftToChoose()
        {
            GameState state = DayState();
            Assert.IsTrue(SchematicRules.CanFindStash(state));
            foreach (EquipmentDefinition item in state.Content.Equipment)
                Learn(state, SchematicKind.Item, item.Id);
            foreach (PartDefinition part in state.Content.Parts.Skip(1))
                Learn(state, SchematicKind.Part, part.Id);
            Assert.IsFalse(SchematicRules.CanFindStash(state));
        }

        // ---------- schemat przedmiotu ----------

        [Test]
        public void ItemSchematic_GivesOneMoreSlot_OnlyForThatItem()
        {
            GameState state = DayState(null, null, "wire", "hook", "cloth", "strap", "spring");
            TestHelpers.SetTrait(state, 0, "handyman");
            TestHelpers.SetTrait(state, 1, "farmer");
            EquipmentDefinition rope = state.Content.FindEquipment("rope");
            Learn(state, SchematicKind.Item, "rope");

            Assert.AreEqual(2, WorkshopRules.UpgradeSlots(state, state.Residents[1], rope));
            Assert.AreEqual(3, WorkshopRules.UpgradeSlots(state, state.Residents[0], rope));
            Assert.AreEqual(1, WorkshopRules.UpgradeSlots(state, state.Residents[1], state.Content.FindEquipment("lantern")));

            new SetWorkshopOrderCommand(new WorkshopOrder("rope", new[] { "cloth", "strap" })).Execute(state);
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 1, "workshop"), "ze schematem dwa ulepszenia zrobi kazdy");
        }

        // ---------- schemat części ----------

        [Test]
        public void Part_NeedsSchematicAndMaterial()
        {
            GameState state = DayState();
            WorkshopOrder order = WorkshopOrder.ForPart("spring");
            Assert.AreEqual(WorkshopBlockReason.NoSchematic, WorkshopRules.BlockReason(state, order));
            Assert.AreEqual(WorkshopBlockReason.UnknownItem, WorkshopRules.BlockReason(state, WorkshopOrder.ForPart("gear")));
            CollectionAssert.DoesNotContain(AssignmentRules.TargetsToday(state), "workshop");

            Learn(state, SchematicKind.Part, "spring");
            Assert.AreEqual(WorkshopBlockReason.None, WorkshopRules.BlockReason(state, order));
            CollectionAssert.Contains(AssignmentRules.TargetsToday(state), "workshop", "Warsztat przydaje sie juz bez czesci");

            state.Storehouse.Stone.RemoveResource(state.Storehouse.Stone.CurrentAmount);
            Assert.AreEqual(WorkshopBlockReason.NotEnoughMaterial, WorkshopRules.BlockReason(state, order));
        }

        [Test]
        public void Part_MadeInOneDay_TakesWoodAndStone()
        {
            GameState state = DayState();
            Learn(state, SchematicKind.Part, "spring");
            int wood = state.Storehouse.Wood.CurrentAmount;
            int stone = state.Storehouse.Stone.CurrentAmount;
            new SetWorkshopOrderCommand(WorkshopOrder.ForPart("spring")).Execute(state);
            TestHelpers.Assign(state, 0, "workshop");
            Assert.AreEqual(10, ActionRules.CostToday(state, ResourceType.Wood));
            Assert.AreEqual(10, ActionRules.CostToday(state, ResourceType.Stone));

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Parts.Count("spring"));
            Assert.AreEqual((wood - 10, stone - 10), (state.Storehouse.Wood.CurrentAmount, state.Storehouse.Stone.CurrentAmount));
            Assert.AreEqual("spring", state.CraftedPartId);
            Assert.IsNull(state.WorkshopOrder);
            Assert.IsTrue(SchematicRules.Knows(state, SchematicKind.Part, "spring"), "schemat dziala do konca gry");
        }

        [Test]
        public void Order_PartAndItem_AreDifferent()
        {
            Assert.IsTrue(WorkshopOrder.ForPart("wire").SameAs(WorkshopOrder.ForPart("wire")));
            Assert.IsFalse(WorkshopOrder.ForPart("wire").SameAs(WorkshopOrder.ForPart("hook")));
            Assert.IsFalse(WorkshopOrder.ForPart("wire").SameAs(new WorkshopOrder("rope")));
        }

        // ---------- zapis ----------

        [Test]
        public void Schematics_SurviveSaveAndLoad()
        {
            GameState state = DayState(new SeededRandom(3), TestHelpers.WoundContent(Stash));
            Learn(state, SchematicKind.Part, "spring");
            new SetWorkshopOrderCommand(WorkshopOrder.ForPart("spring")).Execute(state);
            Expedition expedition = AtStash(state);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            CollectionAssert.AreEqual(state.Schematics, loaded.Schematics);
            Assert.IsTrue(state.WorkshopOrder.SameAs(loaded.WorkshopOrder));
            CollectionAssert.AreEqual(expedition.PendingEvent.Schematics, loaded.Expeditions[0].PendingEvent.Schematics);

            new ResolveExpeditionEventCommand(expedition.Id, "calm2").Execute(state);
            loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            CollectionAssert.AreEqual(expedition.SchematicFinds, loaded.Expeditions[0].SchematicFinds);
        }
    }
}
