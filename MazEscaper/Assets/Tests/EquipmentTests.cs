using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Przedmioty na wyprawie (GDD 4.10): miejsca, użycia, ulepszenia i rozwiązywanie zdarzeń.
    public class EquipmentTests
    {
        private const int Near = TestHelpers.Near;

        private static GameState EveningState(params string[] events)
        {
            return EveningState(new FakeRandom(), events);
        }

        private static GameState EveningState(IRandom random, params string[] hazards)
        {
            GameState state = TestHelpers.MakeState(random: random, content: TestHelpers.WoundContent(hazards.Length > 0 ? hazards : new[] { "none" }),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Labyrinth.Get(Near).HazardIds.AddRange(hazards.Where(id => HazardRules.IsHazard(state.Content.FindExpeditionEvent(id))));
            state.Phase = Phase.Evening;
            return state;
        }

        private static ExpeditionPlan Plan(params EquipmentItem[] items)
        {
            return Plan(MissionType.Mapping, items);
        }

        private static ExpeditionPlan Plan(MissionType mission, params EquipmentItem[] items)
        {
            return new ExpeditionPlan(mission, Near, new[] { 0, 1 }, false, items.Select(item => item.Id));
        }

        // Wymarsz: rano ekipa stoi przed pierwszym zdarzeniem.
        private static Expedition Depart(GameState state, ExpeditionPlan plan)
        {
            var command = new PlanExpeditionCommand(plan);
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        private static void Choose(GameState state, Expedition expedition, string optionId, int? memberId = null)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId, null, memberId).Execute(state);
        }

        private static void Return(GameState state, Expedition expedition)
        {
            while (!expedition.IsFinished)
                PhaseSystem.NextPhase(state);
        }

        // ---------- pakowanie ----------

        [Test]
        public void Plan_TakesItems_UndoAndCancelReturnThem()
        {
            GameState state = EveningState();
            EquipmentItem lantern = TestHelpers.AddItem(state, "lantern", "plate");
            var plan = new PlanExpeditionCommand(Plan(lantern));

            plan.Execute(state);
            Assert.AreEqual(0, state.Equipment.Count("lantern"));
            var cancel = new CancelExpeditionCommand(plan.Expedition.Id);
            cancel.Execute(state);
            Assert.AreSame(lantern, state.Equipment.Find(lantern.Id));
            cancel.Undo(state);
            Assert.AreEqual(0, state.Equipment.Count("lantern"));
            CollectionAssert.AreEqual(new[] { lantern.Id }, plan.Expedition.ToPlan().ItemIds);

            plan.Undo(state);
            Assert.AreSame(lantern, state.Equipment.Find(lantern.Id));
        }

        [Test]
        public void Plan_Slots_OnePerPerson_StrapIsFree()
        {
            GameState state = EveningState();
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            EquipmentItem other = TestHelpers.AddItem(state, "rope");
            EquipmentItem crowbar = TestHelpers.AddItem(state, "crowbar");
            EquipmentItem pads = TestHelpers.AddItem(state, "pads");
            EquipmentItem lantern = TestHelpers.AddItem(state, "lantern", "strap");

            ExpeditionBlockReason Reason(params EquipmentItem[] items) => ExpeditionRules.Estimate(state, Plan(items)).BlockReason;

            Assert.AreEqual(ExpeditionBlockReason.EquipmentRepeated, Reason(rope, other));
            Assert.AreEqual(ExpeditionBlockReason.TooMuchEquipment, Reason(rope, crowbar, pads));
            Assert.AreEqual(ExpeditionBlockReason.None, Reason(rope, crowbar, lantern), "z Paskiem nie zajmuje miejsca");
            state.Equipment.Remove(rope.Id);
            Assert.AreEqual(ExpeditionBlockReason.EquipmentMissing, Reason(rope));
        }

        // 5 + 1 + 5 = 11 ponad budżet 10: Latarka oszczędza nocleg.
        [Test]
        public void Lantern_ExtendsTimeLimit_SpringAddsOne()
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 5;
            EquipmentItem lantern = TestHelpers.AddItem(state, "lantern");
            EquipmentItem rope = TestHelpers.AddItem(state, "rope", "spring");

            Assert.AreEqual(2, ExpeditionRules.Estimate(state, Plan()).Days);
            ExpeditionEstimate lit = ExpeditionRules.Estimate(state, Plan(lantern, rope));
            Assert.AreEqual(1, lit.Days);
            Assert.AreEqual(15, lit.TimeLimit);
            Assert.AreEqual(15, ExpeditionRules.TimeBudget(state.Config, Depart(state, Plan(lantern, rope))));
        }

        [Test]
        public void Estimate_CrewDice_CountsPeople()
        {
            GameState state = EveningState();
            Assert.AreEqual(6, ExpeditionRules.Estimate(state, Plan()).CrewDice);
            Assert.AreEqual(9, ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1, 2 })).CrewDice);
        }

        // ---------- użycia ----------

        // Lina traci użycie tylko wtedy, gdy rozwiązała zdarzenie.
        [TestCase(true)]
        [TestCase(false)]
        public void Rope_SolvesOneEvent_UnusedComesBack(bool use)
        {
            GameState state = EveningState("trap");
            Expedition expedition = Depart(state, Plan(TestHelpers.AddUsedItem(state, 1, "rope")));
            int time = expedition.TimeSpent;

            Choose(state, expedition, use ? "rope" : "around");
            Assert.AreEqual(use ? time : time + 3, expedition.TimeSpent);
            Return(state, expedition);

            Assert.AreEqual(use ? 0 : 1, state.Equipment.Count("rope"));
            Assert.AreEqual(use ? 1 : 0, expedition.Result.WornOutItemIds.Count);
        }

        [Test]
        public void TwoUses_ComesBackAfterFirst()
        {
            GameState state = EveningState("collapse");
            EquipmentItem brace = TestHelpers.AddItem(state, "brace");
            Expedition expedition = Depart(state, Plan(brace));
            Choose(state, expedition, "lever");
            StringAssert.StartsWith("Rozporka", expedition.Events[0].Outcome);
            Return(state, expedition);

            Assert.AreEqual(1, state.Equipment.Find(brace.Id).UsesLeft);
        }

        [Test]
        public void Lantern_LosesUseOncePerExpedition_EvenUnused()
        {
            GameState state = EveningState("dark");
            EquipmentItem lantern = TestHelpers.AddItem(state, "lantern", "plate");
            Expedition expedition = Depart(state, Plan(lantern));
            Choose(state, expedition, "lantern");
            Assert.AreEqual(3, lantern.UsesLeft, "uzycie schodzi dopiero po powrocie");
            Return(state, expedition);
            Assert.AreEqual(2, lantern.UsesLeft);
        }

        [Test]
        public void Wire_ReturnsChosenPartAfterLastUse()
        {
            GameState state = EveningState();
            EquipmentItem backpack = state.Equipment.Create(state.Content.FindEquipment("backpack"),
                new[] { state.Content.FindPart("wire") }, state.Content.FindPart("strap"));
            backpack.Use();
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            Expedition expedition = Depart(state, Plan(MissionType.Gathering, backpack));
            Return(state, expedition);

            CollectionAssert.Contains(expedition.Result.WornOutItemIds, backpack.Id);
            Assert.AreEqual(1, state.Parts.Count("strap"));
        }

        [Test]
        public void Backpack_MoreLoot_ItemUsedUp()
        {
            GameState state = EveningState();
            EquipmentItem backpack = TestHelpers.AddUsedItem(state, 1, "backpack");
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            Assert.AreEqual(18, ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, backpack)).LootMin, "2 x 6 + 50%");

            Expedition expedition = Depart(state, Plan(MissionType.Gathering, backpack));
            Return(state, expedition);

            Assert.AreEqual(18, expedition.Result.LootFound);
            Assert.AreEqual(0, state.Equipment.Count("backpack"));
        }

        // ---------- ulepszenia ----------

        // Hak w dowolnym przedmiocie rozwiązuje Rozpadlinę i kosztuje to użycie przedmiotu.
        [Test]
        public void Hook_SolvesChasm_CostsUse()
        {
            GameState state = EveningState("chasm");
            EquipmentItem pads = TestHelpers.AddItem(state, "pads", "hook");
            Expedition expedition = Depart(state, Plan(pads));
            ExpeditionOptionDefinition option = expedition.PendingEvent.Definition.Options.First(o => o.UpgradePartId == "hook");
            Assert.IsTrue(EquipmentRules.Solver(expedition, option).ByUpgrade);

            Choose(state, expedition, option.Id);

            Assert.AreEqual(1, pads.UsesLeft);
            Assert.AreSame(pads, EquipmentRules.Solver(expedition, option).Item, "zostalo jeszcze jedno uzycie");
            pads.Use();
            Assert.IsNull(EquipmentRules.Solver(expedition, option), "zuzyty");
        }

        // Latarka i tak zużywa się w drodze, więc jej ulepszenie działa raz bez dodatkowego użycia.
        [Test]
        public void Hook_InLantern_OncePerExpedition_NoExtraUse()
        {
            GameState state = EveningState("chasm");
            EquipmentItem lantern = TestHelpers.AddItem(state, "lantern", "hook");
            Expedition expedition = Depart(state, Plan(lantern));
            ExpeditionOptionDefinition option = expedition.PendingEvent.Definition.Options.First(o => o.UpgradePartId == "hook");
            Choose(state, expedition, option.Id);

            Assert.IsNull(EquipmentRules.Solver(expedition, option), "raz na wyprawe");
            Assert.AreEqual(2, lantern.UsesLeft);
            Return(state, expedition);
            Assert.AreEqual(1, lantern.UsesLeft);
        }

        [Test]
        public void Solver_FreeFirst_ThenItemMadeForIt_ThenUpgrade()
        {
            GameState state = EveningState("chasm");
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            EquipmentItem pads = TestHelpers.AddItem(state, "pads", "hook");
            Expedition expedition = Depart(state, Plan(pads, rope));
            ExpeditionOptionDefinition option = expedition.PendingEvent.Definition.Options.First(o => o.NeedsEquipment);
            Assert.AreSame(rope, EquipmentRules.Solver(expedition, option).Item);

            GameState other = EveningState("chasm");
            EquipmentItem lantern = TestHelpers.AddItem(other, "lantern", "hook");
            Expedition withLantern = Depart(other, Plan(TestHelpers.AddItem(other, "rope"), lantern));
            Assert.AreSame(lantern, EquipmentRules.Solver(withLantern, option).Item, "nic nie kosztuje");
        }

        [Test]
        public void NotTaken_OptionBlocked()
        {
            GameState state = EveningState("trap");
            Expedition expedition = Depart(state, Plan());
            Assert.AreEqual(ExpeditionChoiceBlockReason.EquipmentMissing, ExpeditionEventRules.BlockReason(state, expedition.Id, "rope"));
        }

        [Test]
        public void Cloth_LessStressForEveryone_NeverBelowZero()
        {
            GameState state = EveningState();
            Expedition expedition = Depart(state, Plan(TestHelpers.AddItem(state, "rope", "cloth")));
            Return(state, expedition);

            Assert.AreEqual(10, state.Residents[0].Stress);
            Assert.AreEqual(10, state.Residents[1].Stress);
            Assert.AreEqual(0, StressRules.LabyrinthDay(state.Config, 4, 50));
        }

        [Test]
        public void Glass_KnowsSurprisesOfPlannedExtraDay()
        {
            GameState state = EveningState(new SeededRandom(3), "fork", "spring");
            state.Config.MappingSurprisesMax = 1;
            state.Config.TravelTimePerSector = 7;
            Expedition expedition = Depart(state, Plan(TestHelpers.AddItem(state, "lantern", "glass")));
            Assert.AreEqual(1, expedition.Foreseen.Count + expedition.Events.Count - 1);
            string foreseen = expedition.Foreseen[0].Id;
            StringAssert.Contains(expedition.Foreseen[0].Name, string.Join("\n", UiExpeditionRoad.Rows(state, expedition).ConvertAll(row => row.value)));
            Assert.AreEqual(1, SaveMapper.ToState(SaveMapper.ToData(state), state.Content).Expeditions[0].Foreseen.Count);

            while (expedition.PendingEvent != null)
                TestHelpers.ChooseFirstPossible(state, expedition);
            for (int i = 0; i < 2; i++)
                PhaseSystem.NextPhase(state);

            Assert.IsEmpty(expedition.Foreseen);
            Assert.AreEqual(foreseen, expedition.Events.Last().Definition.Id);
        }

        // ---------- działanie poza zdarzeniami ----------

        [Test]
        public void Pads_StopWound_LoseUse()
        {
            GameState state = EveningState("trap");
            state.Residents[0].Stress = 60;
            EquipmentItem pads = TestHelpers.AddUsedItem(state, 1, "pads", "spring");
            Expedition expedition = Depart(state, Plan(pads));
            ExpeditionOptionDefinition run = expedition.PendingEvent.Definition.FindOption("run");
            Assert.IsTrue(ExpeditionEventRules.WoundsActor(state, expedition.PendingEvent.Definition, run, state.Residents[0]));

            Choose(state, expedition, "run", 0);

            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsNull(expedition.Events[0].WoundedId);
            Assert.IsTrue(pads.IsWornOut);
            StringAssert.Contains("Ochraniacze", expedition.Events[0].Outcome);
        }

        // Nocleg z Hamakiem: bez Zmęczenia i bez dodatkowego stresu.
        [TestCase(true)]
        [TestCase(false)]
        public void Hammock_QuietNight(bool taken)
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 6;
            Expedition expedition = Depart(state, taken ? Plan(TestHelpers.AddUsedItem(state, 1, "hammock")) : Plan());
            PhaseSystem.NextPhase(state);

            Assert.IsFalse(expedition.IsFinished, "ekipa nocuje");
            Assert.AreEqual(!taken, StatusRules.Has(state.Residents[0], StatusIds.Fatigue));
            Assert.AreEqual(taken ? 15 : 25, state.Residents[0].Stress);
            Return(state, expedition);
            Assert.AreEqual(0, state.Equipment.Count("hammock"));
        }

        [Test]
        public void Spyglass_ShowsLootNextToMappedSector()
        {
            GameState state = EveningState();
            Expedition expedition = Depart(state, Plan(TestHelpers.AddItem(state, "spyglass")));
            Return(state, expedition);

            Sector further = state.Labyrinth.Get(TestHelpers.Beyond);
            Assert.IsTrue(further.IsScouted);
            Assert.IsFalse(further.IsKnown);
            Assert.IsFalse(state.Labyrinth.Get(TestHelpers.Outer).IsScouted);
            StringAssert.Contains("40", UiMapText.Label(state, further, null));
        }

        [Test]
        public void Items_SurviveSaveAndLoad()
        {
            GameState state = EveningState(new SeededRandom(3), "trap");
            EquipmentItem rope = TestHelpers.AddItem(state, "rope", "strap", "cloth");
            EquipmentItem home = TestHelpers.AddItem(state, "lantern", "plate");
            Expedition expedition = Depart(state, Plan(rope));
            Choose(state, expedition, "rope");
            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            EquipmentItem copy = loaded.Expeditions[0].Items[0];
            Assert.AreEqual((rope.Id, "rope", 1), (copy.Id, copy.Definition.Id, copy.UsesLeft));
            Assert.IsTrue(copy.HasUpgrade("strap") && copy.HasUpgrade("cloth"));
            Assert.IsTrue(loaded.Expeditions[0].HasSolved(rope.Id, false));
            Assert.AreEqual(3, loaded.Equipment.Find(home.Id).UsesLeft);
            Assert.AreEqual(home.Id + 1, loaded.Equipment.NextId);
        }

        // ---------- teksty ----------

        [Test]
        public void Texts_ItemEffectComesFromEvents()
        {
            GameContent content = GameContent.CreatePrototype();
            StringAssert.Contains("Zawalony korytarz albo", UiWorkshopText.ItemEffect(content, content.FindEquipment("crowbar")));
            StringAssert.Contains("Rozpadlina", UiWorkshopText.UpgradeEffect(content, content.FindPart("hook")));
            foreach (EquipmentDefinition item in content.Equipment)
                Assert.IsNotEmpty(UiWorkshopText.ItemEffect(content, item), item.Id);
            foreach (PartDefinition part in content.Parts)
                Assert.AreNotEqual("bez dzialania", UiWorkshopText.UpgradeEffect(content, part), part.Id);
        }

        [Test]
        public void Texts_EstimateNamesItemThatAnswersHazard()
        {
            GameState state = EveningState("trap");
            ExpeditionPlan with = Plan(TestHelpers.AddItem(state, "rope"));
            Assert.AreEqual("Lina", UiExpeditionPlanText.Hazards(state, with)[0].By);
            HazardAnswer open = UiExpeditionPlanText.Hazards(state, Plan())[0];
            Assert.IsNull(open.By);
            StringAssert.Contains("Lina", open.Missing);
        }
    }
}
