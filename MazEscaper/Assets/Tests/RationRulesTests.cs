using System;
using System.Linq;
using NUnit.Framework;
using Core;

namespace Tests
{
    // Racje przy niedoborze (GDD 4.5): 5 mieszkańców po 4 żywności, razem 20.
    public class RationRulesTests
    {
        private static readonly TraitDefinition Frugal =
            new TraitDefinition("frugal", "Skromny", TraitDomain.Survival, consumptionPercent: -25);

        private static void ToEvening(GameState state)
        {
            PhaseSystem.NextPhase(state); // Dzień
            PhaseSystem.NextPhase(state); // Wieczór (rozliczenie)
        }

        [Test]
        public void FeedingOrder_EatFirstAtFront_RestInListOrder()
        {
            var state = TestHelpers.MakeState();
            state.Residents[3].EatsFirst = true;
            state.Residents[1].EatsFirst = true;

            CollectionAssert.AreEqual(new[] { 1, 3, 0, 2, 4 }, RationRules.FeedingOrder(state).Select(r => r.Id));
        }

        [TestCase(20, new int[0])]
        [TestCase(19, new[] { 4 })]
        [TestCase(12, new[] { 3, 4 })]
        [TestCase(0, new[] { 0, 1, 2, 3, 4 })]
        public void Unfed_NoPriority_LastInListGoHungry(int available, int[] expected)
        {
            var state = TestHelpers.MakeState();

            CollectionAssert.AreEqual(expected, RationRules.Unfed(state, available, 4));
        }

        [Test]
        public void Unfed_EatFirst_IsFedBeforeOthers()
        {
            var state = TestHelpers.MakeState();
            state.Residents[4].EatsFirst = true;

            CollectionAssert.AreEqual(new[] { 2, 3 }, RationRules.Unfed(state, 12, 4));
        }

        // Kto się nie mieści, odpada, ale dalszy z mniejszą dawką (Skromny: 3) jeszcze zje.
        [Test]
        public void Unfed_SmallerRationLaterInQueue_StillFits()
        {
            var state = TestHelpers.MakeState();
            state.Residents[4] = new Resident(4, "Skromny", Frugal);

            CollectionAssert.AreEqual(new[] { 2, 3 }, RationRules.Unfed(state, 11, 4));
        }

        [Test]
        public void CanToggleEatFirst_OnlyInDayPhaseAndForExistingResident()
        {
            var state = TestHelpers.MakeState();
            Assert.IsFalse(RationRules.CanToggleEatFirst(state, 0));

            state.Phase = Phase.Day;
            Assert.IsTrue(RationRules.CanToggleEatFirst(state, 0));
            Assert.IsFalse(RationRules.CanToggleEatFirst(state, 99));
        }

        [Test]
        public void ToggleEatFirstCommand_ExecuteAndUndo()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            var command = new ToggleEatFirstCommand(2);

            command.Execute(state);
            Assert.IsTrue(state.Residents[2].EatsFirst);
            command.Undo(state);
            Assert.IsFalse(state.Residents[2].EatsFirst);
        }

        [Test]
        public void ToggleEatFirstCommand_OutsideDay_Throws()
        {
            var state = TestHelpers.MakeState();

            Assert.Throws<InvalidOperationException>(() => new ToggleEatFirstCommand(0).Execute(state));
        }

        [Test]
        public void Evening_FoodShortage_UnfedGetHungerAndLoseOnePoint()
        {
            var state = TestHelpers.MakeState(food: 12);
            state.Residents[4].EatsFirst = true;
            ToEvening(state);

            CollectionAssert.AreEqual(new[] { 2, 3 }, state.EveningReport.HungryResidentIds);
            Assert.IsTrue(StatusRules.Has(state.Residents[2], StatusIds.Hunger));
            Assert.IsTrue(StatusRules.Has(state.Residents[3], StatusIds.Hunger));
            Assert.IsFalse(StatusRules.Has(state.Residents[4], StatusIds.Hunger));
            Assert.AreEqual(0, state.Storehouse.Food.CurrentAmount);

            PhaseSystem.NextPhase(state); // Poranek dnia 2
            PhaseSystem.NextPhase(state); // Dzień
            Assert.AreEqual(2, AssignmentRules.FreePoints(state, 2));
            Assert.AreEqual(3, AssignmentRules.FreePoints(state, 4));
        }

        [Test]
        public void Evening_WaterShortage_GivesThirstNotHunger()
        {
            var state = TestHelpers.MakeState(food: 80, water: 16);
            ToEvening(state);

            CollectionAssert.AreEqual(new[] { 4 }, state.EveningReport.ThirstyResidentIds);
            Assert.IsTrue(StatusRules.Has(state.Residents[4], StatusIds.Thirst));
            Assert.IsFalse(StatusRules.Has(state.Residents[4], StatusIds.Hunger));
        }

        // GDD 5.8: Głód znika po posiłku i nie daje okresu ochronnego.
        [Test]
        public void Evening_FedAgain_HungerRemovedWithoutProtection()
        {
            var state = TestHelpers.MakeState(food: 16);
            ToEvening(state);
            Assert.IsTrue(StatusRules.Has(state.Residents[4], StatusIds.Hunger));

            state.Storehouse.Food.AddResource(40);
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state); // Wieczór dnia 2

            Assert.IsFalse(StatusRules.Has(state.Residents[4], StatusIds.Hunger));
            Assert.AreEqual(0, state.Residents[4].ProtectedUntilDay);
        }

        [Test]
        public void Evening_HungryTwice_KeepsOneHungerStatus()
        {
            var state = TestHelpers.MakeState(food: 16);
            ToEvening(state);
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Residents[4].Statuses.Count(s => s.Definition.Id == StatusIds.Hunger));
        }

        // Prognoza woła CalculateReport: liczy, kto będzie głodny, ale nikomu nie nadaje statusu.
        [Test]
        public void CalculateReport_ListsHungryWithoutGrantingStatus()
        {
            var state = TestHelpers.MakeState(food: 12);

            EveningReport report = EveningPhaseSystem.CalculateReport(state);

            CollectionAssert.AreEqual(new[] { 3, 4 }, report.HungryResidentIds);
            Assert.IsTrue(state.Residents.All(r => r.Statuses.Count == 0));
        }
    }
}
