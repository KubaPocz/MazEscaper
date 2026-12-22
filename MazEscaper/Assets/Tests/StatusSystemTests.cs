using NUnit.Framework;
using Core;

namespace Tests
{
    public class StatusSystemTests
    {
        private static readonly StatusDefinition Cold = new StatusDefinition("cold", "Przeziebienie", true, 1, 2);
        private static readonly StatusDefinition Burn = new StatusDefinition("burn", "Oparzenie", true, 0, 1, true, new[] { "farm" });
        private static readonly StatusDefinition Hunger = new StatusDefinition("hunger", "Glod", true, 1, null, false);
        private static readonly StatusDefinition Rested = new StatusDefinition("rested", "Wypoczety", false, 0, 1);
        private static readonly StatusDefinition Skilled = new StatusDefinition("skilled", "Wprawa", false, 0, 3);

        private static void Advance(GameState state, int phases)
        {
            for (int i = 0; i < phases; i++)
                PhaseSystem.NextPhase(state);
        }

        [Test]
        public void Grant_AddsStatusWithDurationAndLogs()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];

            Assert.IsTrue(StatusSystem.Grant(state, resident, Cold, false));
            Assert.AreEqual(2, StatusRules.Find(resident, "cold").DaysLeft);
            Assert.AreEqual(1, state.EventLog.Entries.Count);
        }

        [Test]
        public void Grant_NotAllowed_ReturnsFalseAndChangesNothing()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Cold, false);

            Assert.IsFalse(StatusSystem.Grant(state, resident, Cold, false));
            Assert.AreEqual(1, resident.Statuses.Count);
            Assert.AreEqual(1, state.EventLog.Entries.Count);
        }

        [Test]
        public void Grant_PositiveAgain_RefreshesWithoutShortening()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Skilled, true);
            StatusRules.Find(resident, "skilled").DaysLeft = 1;

            Assert.IsTrue(StatusSystem.Grant(state, resident, Skilled, true));
            Assert.AreEqual(3, StatusRules.Find(resident, "skilled").DaysLeft);
            Assert.AreEqual(1, resident.Statuses.Count);
        }

        [Test]
        public void EndOfDay_CountsDownAndRemovesAtZero_UntimedStays()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Cold, false);
            StatusSystem.Grant(state, resident, Hunger, false);

            StatusSystem.EndOfDay(state);
            Assert.AreEqual(1, StatusRules.Find(resident, "cold").DaysLeft);

            StatusSystem.EndOfDay(state);
            Assert.IsFalse(StatusRules.Has(resident, "cold"));
            Assert.IsTrue(StatusRules.Has(resident, "hunger"));
        }

        // GDD 2.2: status nadany rano działa od razu; na 2 dni = dzień nadania i następny.
        [Test]
        public void MorningGrant_TwoDays_ActiveOnDayOneAndTwo()
        {
            var state = TestHelpers.MakeState(); // dzień 1, Poranek
            StatusSystem.Grant(state, state.Residents[0], Cold, false);
            DiceSystem.RollMorning(state); // jak w grze: rzut rano po porannych wydarzeniach

            Advance(state, 1); // dzień 1, Dzień
            Assert.AreEqual(2, AssignmentRules.FreeDiceCount(state, 0));
            Advance(state, 3); // dzień 2, Dzień
            Assert.AreEqual(2, AssignmentRules.FreeDiceCount(state, 0));
            Advance(state, 3); // dzień 3, Dzień
            Assert.AreEqual(3, AssignmentRules.FreeDiceCount(state, 0));
        }

        // GDD 2.2: status nadany wieczorem działa od następnego dnia; na 2 dni = dwa kolejne dni.
        [Test]
        public void EveningGrant_TwoDays_ActiveOnNextTwoDays()
        {
            var state = TestHelpers.MakeState();
            Advance(state, 2); // dzień 1, Wieczór (po rozliczeniu)
            StatusSystem.Grant(state, state.Residents[0], Cold, false);

            Advance(state, 2); // dzień 2, Dzień
            Assert.AreEqual(2, AssignmentRules.FreeDiceCount(state, 0));
            Advance(state, 3); // dzień 3, Dzień
            Assert.AreEqual(2, AssignmentRules.FreeDiceCount(state, 0));
            Advance(state, 3); // dzień 4, Dzień
            Assert.AreEqual(3, AssignmentRules.FreeDiceCount(state, 0));
        }

        // Koniec negatywnego statusu wieczorem dnia X: brak nowych negatywnych z czynności wieczorem X i X+1.
        [Test]
        public void EndOfNegative_ProtectsAgainstActivityStatusesForOneDay()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Burn, false); // 1 dzień
            Advance(state, 2); // dzień 1, Wieczór: Oparzenie się skończyło

            Assert.IsFalse(StatusRules.Has(resident, "burn"));
            Assert.AreEqual(2, resident.ProtectedUntilDay);
            Assert.IsFalse(StatusSystem.Grant(state, resident, Burn, true));

            Advance(state, 3); // dzień 2, Wieczór
            Assert.IsFalse(StatusSystem.Grant(state, resident, Burn, true));

            Advance(state, 3); // dzień 3, Wieczór
            Assert.IsTrue(StatusSystem.Grant(state, resident, Burn, true));
        }

        [Test]
        public void Remove_HungerGivesNoProtection_OtherNegativeDoes()
        {
            var state = TestHelpers.MakeState();
            var hungry = state.Residents[0];
            var sick = state.Residents[1];
            StatusSystem.Grant(state, hungry, Hunger, false);
            StatusSystem.Grant(state, sick, Cold, false);

            Assert.IsTrue(StatusSystem.Remove(state, hungry, "hunger"));
            Assert.IsTrue(StatusSystem.Remove(state, sick, "cold"));

            Assert.AreEqual(0, hungry.ProtectedUntilDay);
            Assert.AreEqual(state.CurrentDay + 1, sick.ProtectedUntilDay);
            Assert.IsFalse(StatusSystem.Remove(state, sick, "cold"));
        }

        [Test]
        public void EndOfPositive_GivesNoProtection()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Rested, false);

            StatusSystem.EndOfDay(state);

            Assert.IsFalse(StatusRules.Has(resident, "rested"));
            Assert.AreEqual(0, resident.ProtectedUntilDay);
        }

        [Test]
        public void BlockedPosition_CannotAssign_RestAndOtherPositionStillOpen()
        {
            var state = TestHelpers.MakeState();
            StatusSystem.Grant(state, state.Residents[0], Burn, false);
            state.Phase = Phase.Day;

            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "farm"));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "well"));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, AssignmentPlan.RestId));
        }

        [Test]
        public void DicePenalty_RollsFewerDice()
        {
            var state = TestHelpers.MakeState();
            StatusSystem.Grant(state, state.Residents[0], Cold, false);
            TestHelpers.SetDice(state, TestHelpers.DefaultDieValue); // rzut po nadaniu statusu
            state.Phase = Phase.Day;
            Assert.AreEqual(2, AssignmentRules.AvailableDice(state, state.Residents[0]));

            TestHelpers.AddDie(state, 0, "farm");
            TestHelpers.AddDie(state, 0, "farm");

            Assert.AreEqual(0, AssignmentRules.FreeDiceCount(state, 0));
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, AssignmentPlan.RestId));
        }
    }
}
