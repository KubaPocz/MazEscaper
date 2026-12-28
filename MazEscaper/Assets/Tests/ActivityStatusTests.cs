using System.Linq;
using NUnit.Framework;
using Core;

namespace Tests
{
    // Statusy z czynności (GDD 5.6, 5.8). Mieszkańcy po 3 kości, uprawa ma ryzyko Oparzenia 5% za kość.
    public class ActivityStatusTests
    {
        private static GameState DayState(FakeRandom random = null)
        {
            var state = TestHelpers.MakeState(food: 400, water: 400, random: random ?? new FakeRandom());
            PhaseSystem.NextPhase(state); // Dzień 1
            return state;
        }

        private static void Assign(GameState state, int residentId, string targetId, int points)
        {
            for (int i = 0; i < points; i++)
                TestHelpers.Assign(state, residentId, targetId);
        }

        // Z Dnia do Dnia następnego (przez Wieczór i Poranek).
        private static void NextDay(GameState state)
        {
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);
        }

        private static bool Has(GameState state, int residentId, string statusId)
        {
            return StatusRules.Has(state.Residents[residentId], statusId);
        }

        // ---------- Ryzyko stanowiska (Oparzenie) ----------

        [TestCase(1, 0.05f)]
        [TestCase(3, 0.15f)]
        public void RiskChance_FivePercentPerPointOnFarm(int points, float expected)
        {
            var state = DayState();
            Assign(state, 0, "farm", points);

            Assert.AreEqual(expected, ActivityRules.RiskChance(state, state.Residents[0], state.Content.FindPosition("farm")), 0.0001f);
        }

        [Test]
        public void RiskChance_WellHasNoRisk_RestedHalvesFarmRisk()
        {
            var state = DayState();
            Assign(state, 0, "well", 3);
            Assign(state, 1, "farm", 2);
            StatusSystem.Grant(state, state.Residents[1], state.Content.FindStatus(StatusIds.Rested), false);

            Assert.AreEqual(0f, ActivityRules.RiskChance(state, state.Residents[0], state.Content.FindPosition("well")));
            Assert.AreEqual(0.05f, ActivityRules.RiskChance(state, state.Residents[1], state.Content.FindPosition("farm")), 0.0001f);
        }

        [Test]
        public void Evening_RiskHit_GivesBurnThatBlocksFarmNextDay()
        {
            var random = new FakeRandom { ChanceResult = true };
            var state = DayState(random);
            Assign(state, 0, "farm", 2);

            NextDay(state);

            // Pierwszy rzut to ryzyko wieczorem (2 pkt x 5%); kolejny to poranny rzut na wydarzenie w osadzie.
            Assert.AreEqual(0.10f, random.ChanceRequests[0], 0.0001f);
            Assert.IsTrue(Has(state, 0, "burn"));
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "farm"));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "well"));
        }

        [Test]
        public void Evening_RiskMiss_NoBurn()
        {
            var state = DayState(new FakeRandom { ChanceResult = false });
            Assign(state, 0, "farm", 3);

            NextDay(state);

            Assert.IsFalse(Has(state, 0, "burn"));
        }

        // Oparzenie trwa 1-2 dni: długość losuje IRandom.
        [TestCase(false, 1)]
        [TestCase(true, 2)]
        public void Burn_DurationRolledBetweenOneAndTwoDays(bool rollMax, int expectedDays)
        {
            var random = new FakeRandom { ChanceResult = true, NextIntReturnsMax = rollMax };
            var state = DayState(random);
            Assign(state, 0, "farm", 1);

            NextDay(state);

            Assert.AreEqual(expectedDays, StatusRules.Find(state.Residents[0], "burn").DaysLeft);
        }

        // ---------- Zmęczenie i Wyczerpanie ----------

        [Test]
        public void IsWorkDay_AnyWorkDie_NotDayOffOrIdle()
        {
            var state = DayState();
            Assign(state, 0, "farm", 1);
            Assign(state, 1, AssignmentPlan.RestId, 1);

            Assert.IsTrue(ActivityRules.IsWorkDay(state, state.Residents[0]));
            Assert.IsFalse(ActivityRules.IsWorkDay(state, state.Residents[1]));
            Assert.IsFalse(ActivityRules.IsWorkDay(state, state.Residents[2]));
        }

        [Test]
        public void Fatigue_AfterThreeWorkDaysInARow()
        {
            var state = DayState();
            for (int day = 0; day < 3; day++)
            {
                Assign(state, 0, "well", 1);
                Assert.IsFalse(Has(state, 0, StatusIds.Fatigue), "dzien " + (day + 1));
                NextDay(state);
            }

            Assert.IsTrue(Has(state, 0, StatusIds.Fatigue));
            Assert.AreEqual(2, AssignmentRules.AvailableDice(state, state.Residents[0]));
        }

        [Test]
        public void Fatigue_DayOffResetsTheStreak()
        {
            var state = DayState();
            Assign(state, 0, "well", 3);
            NextDay(state);
            Assign(state, 0, "well", 3);
            NextDay(state);
            Assign(state, 0, AssignmentPlan.RestId, 1);
            NextDay(state);
            Assign(state, 0, "well", 3);
            NextDay(state);

            Assert.IsFalse(Has(state, 0, StatusIds.Fatigue));
            Assert.AreEqual(1, state.Residents[0].ConsecutiveWorkDays);
        }

        [Test]
        public void Fatigue_RemovedByOneDayOff()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Fatigue), false);
            Assign(state, 0, AssignmentPlan.RestId, 1);

            NextDay(state);

            Assert.IsFalse(Has(state, 0, StatusIds.Fatigue));
        }

        // Zmęczenie nadane wieczorem dnia X, dwa kolejne dni bez odpoczynku: wieczorem X+2 Wyczerpanie.
        [Test]
        public void Fatigue_TwoDaysWithoutRest_BecomesExhaustion()
        {
            var state = DayState();
            for (int day = 0; day < 3; day++)
            {
                Assign(state, 0, "well", 3);
                NextDay(state);
            }
            Assert.IsTrue(Has(state, 0, StatusIds.Fatigue));

            Assign(state, 0, "well", 2);
            NextDay(state);
            Assert.IsTrue(Has(state, 0, StatusIds.Fatigue));

            Assign(state, 0, "well", 2);
            NextDay(state);

            Assert.IsFalse(Has(state, 0, StatusIds.Fatigue));
            Assert.IsTrue(Has(state, 0, StatusIds.Exhaustion));
            Assert.AreEqual(1, StatusRules.NegativeCount(state.Residents[0]));
        }

        [Test]
        public void Exhaustion_BlocksAllWorkButNotRest_RemovedAfterTwoRestDays()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Exhaustion), false);

            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "farm"));
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "well"));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, AssignmentPlan.RestId));

            Assign(state, 0, AssignmentPlan.RestId, 1);
            NextDay(state);
            Assert.IsTrue(Has(state, 0, StatusIds.Exhaustion));
            Assert.AreEqual(1, StatusRules.Find(state.Residents[0], StatusIds.Exhaustion).RestDays);

            Assign(state, 0, AssignmentPlan.RestId, 1);
            NextDay(state);
            Assert.IsFalse(Has(state, 0, StatusIds.Exhaustion));
        }

        // ---------- Wypoczęty ----------

        [Test]
        public void Rested_DayOffAndFullRations_ActiveNextDay()
        {
            var state = DayState();
            Assign(state, 0, AssignmentPlan.RestId, 1);

            NextDay(state);
            Assert.IsTrue(Has(state, 0, StatusIds.Rested));
            Assert.IsFalse(Has(state, 1, StatusIds.Rested));
            Assert.AreEqual(1, state.Dice.Of(0).RerollsLeft);

            NextDay(state);
            Assert.IsFalse(Has(state, 0, StatusIds.Rested));
        }

        [Test]
        public void Rested_WithRestCorner_ActiveForTwoDays()
        {
            var state = DayState();
            state.SettlementUpgrades.Add("rest_corner");
            Assign(state, 0, AssignmentPlan.RestId, 1);

            NextDay(state);
            NextDay(state);
            Assert.IsTrue(Has(state, 0, StatusIds.Rested), "drugi dzien");
            Assert.AreEqual(1, state.Dice.Of(0).RerollsLeft, "nowy przerzut kazdego dnia");

            NextDay(state);
            Assert.IsFalse(Has(state, 0, StatusIds.Rested));
        }

        [Test]
        public void Rested_NotGrantedWhenHungry()
        {
            var state = TestHelpers.MakeState(food: 0, water: 400, random: new FakeRandom());
            PhaseSystem.NextPhase(state);
            Assign(state, 0, AssignmentPlan.RestId, 1);

            NextDay(state);

            Assert.IsTrue(Has(state, 0, StatusIds.Hunger));
            Assert.IsFalse(Has(state, 0, StatusIds.Rested));
        }

        // ---------- Wprawa ----------

        [Test]
        public void Skill_ThreePointsOnSamePositionTwoDaysInARow()
        {
            var state = DayState();
            Assign(state, 0, "well", 3);
            NextDay(state);
            Assert.IsFalse(Has(state, 0, StatusIds.Skill));

            Assign(state, 0, "well", 3);
            NextDay(state);

            ResidentStatus skill = StatusRules.Find(state.Residents[0], StatusIds.Skill);
            Assert.IsNotNull(skill);
            Assert.AreEqual("well", skill.TargetId);
        }

        [Test]
        public void Skill_NotForDifferentPositionsOrFewerPoints()
        {
            var state = DayState();
            Assign(state, 0, "well", 3);
            Assign(state, 1, "well", 2);
            NextDay(state);
            Assign(state, 0, "farm", 3);
            Assign(state, 1, "well", 3);
            NextDay(state);

            Assert.IsFalse(Has(state, 0, StatusIds.Skill));
            Assert.IsFalse(Has(state, 1, StatusIds.Skill));
        }

        // +1 oczko tylko na stanowisku Wprawy: 12 i 15 oczek na studni = 27 (po 2 wody), najwyższy próg +16.
        [Test]
        public void Skill_AddsPipOnItsPositionOnly()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Skill), false, "well");
            Assign(state, 0, "well", 3);
            Assign(state, 1, "well", 3);
            Assign(state, 2, "farm", 3);

            Assert.AreEqual(27 * 2 + 16, ProductionRules.Produced(state, ResourceType.Water));
            Assert.AreEqual(12 * 2 + 5, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void PreviousAssignments_KeepYesterdaysPlanAfterMorningClear()
        {
            var state = DayState();
            Assign(state, 0, "well", 2);

            NextDay(state);

            Assert.AreEqual(0, state.Assignments.Entries.Count);
            Assert.AreEqual(2, state.PreviousAssignments.DiceCount(0, "well"));
        }
    }
}
