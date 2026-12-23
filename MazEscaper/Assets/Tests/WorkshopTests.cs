using Core;
using NUnit.Framework;

namespace Tests
{
    // Warsztat i wyposażenie (prototyp 2.0, Etap 4): kość 4+ i części dają wieczorem przedmiot, który zużywa się na wyprawie.
    public class WorkshopTests
    {
        private const string Workshop = "workshop";
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState DayState(int parts)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            ResourceStore store = state.Storehouse.Parts;
            store.RemoveResource(store.CurrentAmount);
            store.AddResource(parts);
            return state;
        }

        private static int Cost(GameState state)
        {
            return state.Content.FindAction(Workshop).CostPerDie;
        }

        [Test]
        public void Workshop_AvailableOnlyWithParts()
        {
            GameState state = DayState(0);
            CollectionAssert.DoesNotContain(AssignmentRules.TargetsToday(state), Workshop);

            state.Storehouse.Parts.AddResource(Cost(state));
            CollectionAssert.Contains(AssignmentRules.TargetsToday(state), Workshop);
        }

        [Test]
        public void Workshop_NeedsDieFourPlus()
        {
            GameState state = DayState(20);
            TestHelpers.SetDice(state, 3);
            Assert.IsFalse(AssignmentRules.CanAssign(state, 0, 0, Workshop));

            TestHelpers.SetTrait(state, 0, "handyman");
            Assert.IsTrue(AssignmentRules.CanAssign(state, 0, 0, Workshop), "Majsterkowicz: 3 + 1");
        }

        [Test]
        public void Evening_MakesSelectedItem_PaysParts()
        {
            GameState state = DayState(20);
            new SelectWorkshopItemCommand("rope").Execute(state);
            TestHelpers.Assign(state, 0, Workshop);

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Equipment.Count("rope"));
            Assert.AreEqual(20 - Cost(state), state.Storehouse.Parts.CurrentAmount);
            Assert.AreEqual("rope", state.CraftedItemId);

            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);
            Assert.IsNull(state.CraftedItemId, "nastepny wieczor bez pracy w warsztacie");
        }

        [Test]
        public void Select_UndoRestoresPrevious_DefaultIsFirst()
        {
            GameState state = DayState(20);
            Assert.AreSame(state.Content.Equipment[0], EquipmentRules.WorkshopItem(state));
            var command = new SelectWorkshopItemCommand("backpack");

            command.Execute(state);
            Assert.AreEqual("backpack", EquipmentRules.WorkshopItem(state).Id);
            command.Undo(state);

            Assert.AreSame(state.Content.Equipment[0], EquipmentRules.WorkshopItem(state));
            Assert.Throws<System.InvalidOperationException>(() => new SelectWorkshopItemCommand("sword").Execute(state));
        }

        // ---------- na wyprawie ----------

        private static GameState EveningState(params string[] items)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.NoEventsContent(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            foreach (string item in items)
                state.Equipment.Add(item);
            return state;
        }

        private static ExpeditionPlan Plan(MissionType mission, params string[] items)
        {
            return new ExpeditionPlan(mission, North, new[] { 0, 1 }, false, items);
        }

        [Test]
        public void Plan_TakesItems_UndoAndCancelReturnThem()
        {
            GameState state = EveningState("lantern");
            var plan = new PlanExpeditionCommand(Plan(MissionType.Mapping, "lantern"));

            plan.Execute(state);
            Assert.AreEqual(0, state.Equipment.Count("lantern"));
            var cancel = new CancelExpeditionCommand(plan.Expedition.Id);
            cancel.Execute(state);
            Assert.AreEqual(1, state.Equipment.Count("lantern"));
            cancel.Undo(state);
            Assert.AreEqual(0, state.Equipment.Count("lantern"));
            CollectionAssert.AreEqual(new[] { "lantern" }, plan.Expedition.ToPlan().EquipmentIds);

            plan.Undo(state);
            Assert.AreEqual(1, state.Equipment.Count("lantern"));
        }

        [Test]
        public void Plan_MissingOrRepeatedItem_Blocked()
        {
            GameState state = EveningState("rope");

            Assert.AreEqual(ExpeditionBlockReason.EquipmentMissing,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, "lantern")).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.EquipmentMissing,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, "rope", "rope")).BlockReason);
            Assert.IsTrue(ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, "rope")).CanSend);
        }

        // 5 + 1 + 5 = 11 ponad budżet 10: Latarka oszczędza nocleg.
        [Test]
        public void Lantern_ExtendsTimeLimit()
        {
            GameState state = EveningState("lantern");
            state.Config.TravelTimePerSector = 5;

            Assert.AreEqual(2, ExpeditionRules.Estimate(state, Plan(MissionType.Mapping)).Days);
            ExpeditionEstimate lit = ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, "lantern"));
            Assert.AreEqual(1, lit.Days);
            Assert.AreEqual(10 + state.Content.FindEquipment("lantern").ExtraTime, lit.TimeLimit);

            var command = new PlanExpeditionCommand(Plan(MissionType.Mapping, "lantern"));
            command.Execute(state);
            Assert.AreEqual(lit.TimeLimit, ExpeditionRules.TimeBudget(state.Config, command.Expedition));
        }

        [Test]
        public void Backpack_MoreLoot_ItemUsedUp()
        {
            GameState state = EveningState("backpack");
            state.Labyrinth.Get(North).State = SectorState.Mapped;
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, "backpack"));
            Assert.AreEqual(18, estimate.LootMin, "2 x 6 + 50%");

            var command = new PlanExpeditionCommand(Plan(MissionType.Gathering, "backpack"));
            command.Execute(state);
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);

            Assert.AreEqual(18, command.Expedition.Result.LootFound);
            Assert.AreEqual(0, state.Equipment.Count("backpack"), "zuzyty");
        }

        [Test]
        public void Estimate_CrewDice_CountsPeople()
        {
            GameState state = EveningState();

            Assert.AreEqual(6, ExpeditionRules.Estimate(state, Plan(MissionType.Mapping)).CrewDice);
            Assert.AreEqual(9, ExpeditionRules.Estimate(state,
                new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1, 2 })).CrewDice);
        }

        // Lina rozwiązuje jedno zdarzenie; nieużyta wraca do osady.
        [TestCase(true)]
        [TestCase(false)]
        public void Rope_SolvesOneEvent_UnusedComesBack(bool use)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.WoundContent("trap"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Labyrinth.Get(North).HazardIds.Add("trap");
            state.Phase = Phase.Evening;
            state.Equipment.Add("rope");
            var command = new PlanExpeditionCommand(Plan(MissionType.Mapping, "rope"));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            int time = command.Expedition.TimeSpent;

            new ResolveExpeditionEventCommand(command.Expedition.Id, use ? "rope" : "around").Execute(state);
            Assert.AreEqual(use ? time : time + 3, command.Expedition.TimeSpent);
            Assert.AreEqual(!use, ExpeditionEventRules.HasEquipment(command.Expedition, "rope"));
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(command.Expedition.IsFinished);
            Assert.AreEqual(use ? 0 : 1, state.Equipment.Count("rope"));
        }

        // Latarka świeci całą drogę, więc zużywa się także wtedy, gdy nie rozwiązała zdarzenia.
        [Test]
        public void Lantern_NeverComesBack_RopeDoes()
        {
            GameContent content = GameContent.CreatePrototype();
            Assert.IsTrue(content.FindEquipment("lantern").UsedInEvents);
            Assert.IsFalse(content.FindEquipment("lantern").ComesBackUnused);
            Assert.IsTrue(content.FindEquipment("rope").ComesBackUnused);
        }

        [Test]
        public void Rope_NotTaken_OptionBlocked()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.WoundContent("trap"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Labyrinth.Get(North).HazardIds.Add("trap");
            state.Phase = Phase.Evening;
            var command = new PlanExpeditionCommand(Plan(MissionType.Mapping));
            command.Execute(state);
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(ExpeditionChoiceBlockReason.EquipmentMissing,
                ExpeditionEventRules.BlockReason(state, command.Expedition.Id, "rope"));
        }
    }
}
