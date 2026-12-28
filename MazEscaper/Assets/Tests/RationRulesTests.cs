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
            new TraitDefinition("frugal", "Skromny", TraitKind.Settlement, consumptionReduction: 1);

        private static void ToEvening(GameState state)
        {
            PhaseSystem.NextPhase(state); // Dzień
            PhaseSystem.NextPhase(state); // Wieczór (rozliczenie)
        }

        [Test]
        public void FeedingOrder_EatFirstAtFront_RestInListOrder()
        {
            var state = TestHelpers.MakeState();
            state.Residents[3].RationReserved = true;
            state.Residents[1].RationReserved = true;

            CollectionAssert.AreEqual(new[] { 1, 3, 0, 2, 4 }, RationRules.FeedingOrder(state).Select(r => r.Id));
        }

        [TestCase(20, new int[0])]
        [TestCase(19, new[] { 4 })]
        [TestCase(12, new[] { 3, 4 })]
        [TestCase(0, new[] { 0, 1, 2, 3, 4 })]
        public void Unfed_NoPriority_LastInListGoHungry(int available, int[] expected)
        {
            var state = TestHelpers.MakeState();

            CollectionAssert.AreEqual(expected, RationRules.Unfed(state, available, ResourceType.Food));
        }

        [Test]
        public void Unfed_EatFirst_IsFedBeforeOthers()
        {
            var state = TestHelpers.MakeState();
            state.Residents[4].RationReserved = true;

            CollectionAssert.AreEqual(new[] { 2, 3 }, RationRules.Unfed(state, 12, ResourceType.Food));
        }

        // Kto się nie mieści, odpada, ale dalszy z mniejszą dawką (Skromny: 3) jeszcze zje.
        [Test]
        public void Unfed_SmallerRationLaterInQueue_StillFits()
        {
            var state = TestHelpers.MakeState();
            state.Residents[4] = new Resident(4, "Skromny", Frugal);

            CollectionAssert.AreEqual(new[] { 2, 3 }, RationRules.Unfed(state, 11, ResourceType.Food));
        }

        private static GameState DayState(int food, int water)
        {
            var state = TestHelpers.MakeState(food: food, water: water);
            state.Phase = Phase.Day;
            return state;
        }

        [Test]
        public void IsShortage_CountsTodaysProduction()
        {
            var state = DayState(food: 5, water: 80);
            Assert.IsTrue(RationRules.IsShortage(state));

            TestHelpers.AddDie(state, 0, "farm"); // +8 -> 13, za malo
            Assert.IsTrue(RationRules.IsShortage(state));
            TestHelpers.AddDie(state, 0, "farm"); // 8 oczek po 2 + 2 za prog -> 23
            Assert.IsFalse(RationRules.IsShortage(state));
        }

        [Test]
        public void CanReserve_NoShortage_IsFalse()
        {
            var state = DayState(food: 80, water: 80);

            Assert.IsFalse(RationRules.CanReserve(state, 0));
            Assert.IsFalse(RationRules.CanToggleRation(state, 0));
        }

        // 12 żywności = 3 pełne dawki: zaznaczyć można trzy osoby, czwartej już nie.
        [Test]
        public void CanReserve_OnlyAsManyAsFoodAllows()
        {
            var state = DayState(food: 12, water: 80);
            for (int id = 0; id < 3; id++)
            {
                Assert.IsTrue(RationRules.CanReserve(state, id), "osoba " + id);
                new ToggleRationCommand(id).Execute(state);
            }

            Assert.IsFalse(RationRules.CanReserve(state, 3));
            Assert.AreEqual(3, RationRules.ReservedCount(state));
        }

        [Test]
        public void CanReserve_WaterLimitsToo()
        {
            var state = DayState(food: 400, water: 8);
            new ToggleRationCommand(0).Execute(state);
            new ToggleRationCommand(1).Execute(state);

            Assert.IsFalse(RationRules.CanReserve(state, 2));
        }

        // Skromny je 3: przy 7 jednostkach zmieści się zwykła osoba (4) i Skromny (3).
        [Test]
        public void CanReserve_UsesEachPersonsRation()
        {
            var state = DayState(food: 7, water: 80);
            state.Residents[1] = new Resident(1, "Skromny", Frugal);
            new ToggleRationCommand(0).Execute(state);

            Assert.IsFalse(RationRules.CanReserve(state, 2));
            Assert.IsTrue(RationRules.CanReserve(state, 1));
        }

        [Test]
        public void CanToggleRation_UnreserveAlwaysAllowedInDay_NeverOutsideDay()
        {
            var state = DayState(food: 12, water: 80);
            new ToggleRationCommand(0).Execute(state);
            state.Storehouse.Food.AddResource(100); // niedobór znika

            Assert.IsTrue(RationRules.CanToggleRation(state, 0));
            Assert.IsFalse(RationRules.CanToggleRation(state, 99));
            state.Phase = Phase.Evening;
            Assert.IsFalse(RationRules.CanToggleRation(state, 0));
        }

        [Test]
        public void ToggleRationCommand_SecondToggleTurnsOff()
        {
            var state = DayState(food: 12, water: 80);
            var command = new ToggleRationCommand(2);

            command.Execute(state);
            Assert.IsTrue(state.Residents[2].RationReserved);
            command.Execute(state);
            Assert.IsFalse(state.Residents[2].RationReserved);
        }

        [Test]
        public void ToggleRationCommand_NoShortageOrOutsideDay_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ToggleRationCommand(0).Execute(DayState(80, 80)));
            Assert.Throws<InvalidOperationException>(() => new ToggleRationCommand(0).Execute(TestHelpers.MakeState(food: 12)));
        }

        [Test]
        public void Morning_ClearsReservations()
        {
            var state = DayState(food: 12, water: 80);
            new ToggleRationCommand(0).Execute(state);

            PhaseSystem.NextPhase(state); // Wieczór
            PhaseSystem.NextPhase(state); // Poranek

            Assert.AreEqual(0, RationRules.ReservedCount(state));
        }

        [Test]
        public void Evening_FoodShortage_UnfedGetHungerAndLoseOnePoint()
        {
            var state = TestHelpers.MakeState(food: 12);
            state.Residents[4].RationReserved = true;
            ToEvening(state);

            CollectionAssert.AreEqual(new[] { 2, 3 }, state.EveningReport.HungryResidentIds);
            Assert.IsTrue(StatusRules.Has(state.Residents[2], StatusIds.Hunger));
            Assert.IsTrue(StatusRules.Has(state.Residents[3], StatusIds.Hunger));
            Assert.IsFalse(StatusRules.Has(state.Residents[4], StatusIds.Hunger));
            Assert.AreEqual(0, state.Storehouse.Food.CurrentAmount);

            PhaseSystem.NextPhase(state); // Poranek dnia 2
            PhaseSystem.NextPhase(state); // Dzień
            Assert.AreEqual(2, AssignmentRules.FreeDiceCount(state, 2));
            Assert.AreEqual(3, AssignmentRules.FreeDiceCount(state, 4));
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
