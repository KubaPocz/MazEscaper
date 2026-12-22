using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Core;

namespace Tests
{
    // Reguły, z których ekran tłumaczy graczowi stan gry: powód blokady, źródła kary PA,
    // przewidywanie statusów na wieczór i zmiany statusów do raportu.
    public class ReadabilityRulesTests
    {
        private static GameState DayState(int food = 400, int water = 400)
        {
            var state = TestHelpers.MakeState(food: food, water: water, random: new FakeRandom());
            PhaseSystem.NextPhase(state);
            return state;
        }

        private static void Assign(GameState state, int residentId, string targetId, int points)
        {
            for (int i = 0; i < points; i++)
                TestHelpers.Assign(state, residentId, targetId);
        }

        private static StatusDefinition Status(GameState state, string id) => state.Content.FindStatus(id);

        // ---------- Powód blokady ----------

        [Test]
        public void BlockReason_EachReason()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[1], Status(state, "burn"), false);
            Assign(state, 2, "farm", 3);
            Assign(state, 3, "farm", 3);

            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 0, "well"));
            Assert.AreEqual(AssignBlockReason.BlockedByStatus, AssignmentRules.BlockReasonAny(state, 1, "farm"));
            Assert.AreEqual(AssignBlockReason.NoFreeDice, AssignmentRules.BlockReasonAny(state, 2, "well"));
            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.BlockReasonAny(state, 0, "farm"));
            Assert.AreEqual(AssignBlockReason.UnknownTarget, AssignmentRules.BlockReasonAny(state, 0, "x"));
            Assert.AreEqual(AssignBlockReason.UnknownResident, AssignmentRules.BlockReasonAny(state, 99, "farm"));

            state.Phase = Phase.Evening;
            Assert.AreEqual(AssignBlockReason.NotDayPhase, AssignmentRules.BlockReasonAny(state, 0, "well"));
        }

        // Odpoczynek: najwyżej RestDicePerResident punktów na osobę (GDD: odpoczynek to 1 punkt).
        [Test]
        public void BlockReason_RestLimitPerResident()
        {
            var state = DayState();
            Assign(state, 0, AssignmentPlan.RestId, 1);

            Assert.Throws<System.InvalidOperationException>(() => new AssignDieCommand(0, 1, AssignmentPlan.RestId).Execute(state));
            Assert.AreEqual(1, state.Assignments.DiceCount(0, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.RestLimitReached, AssignmentRules.BlockReasonAny(state, 0, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 1, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 0, "well"));
        }

        // Status ma pierwszeństwo przed brakiem punktów: gracz ma zobaczyć trwałą przyczynę.
        [Test]
        public void BlockReason_StatusBeforeNoFreePoints_RestNeverBlockedByStatus()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], Status(state, StatusIds.Exhaustion), false);
            // Wszystkie PA zajęte (z pominięciem limitu odpoczynku, żeby sprawdzić samą kolejność przyczyn).
            for (int i = 0; i < 3; i++)
                TestHelpers.AddDie(state, 0, AssignmentPlan.RestId);

            Assert.AreEqual(AssignBlockReason.BlockedByStatus, AssignmentRules.BlockReasonAny(state, 0, "farm"));
            Assert.AreEqual(AssignBlockReason.NoFreeDice, AssignmentRules.BlockReasonAny(state, 0, AssignmentPlan.RestId));
        }

        [Test]
        public void BlockingStatus_ReturnsTheStatus()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], Status(state, "burn"), false);

            Assert.AreEqual("burn", StatusRules.BlockingStatus(state.Residents[0], "farm").Id);
            Assert.IsNull(StatusRules.BlockingStatus(state.Residents[0], "well"));
        }

        [Test]
        public void ApPenaltySources_OnlyStatusesWithPenalty()
        {
            var state = DayState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Status(state, StatusIds.Hunger), false);
            StatusSystem.Grant(state, resident, Status(state, "burn"), false);
            StatusSystem.Grant(state, resident, Status(state, StatusIds.Rested), false);

            CollectionAssert.AreEqual(new[] { StatusIds.Hunger }, StatusRules.DicePenaltySources(resident).Select(s => s.Id));
        }

        // ---------- Przewidywanie na wieczór ----------

        [Test]
        public void ForecastTonight_FatigueOnThirdFullWorkDay()
        {
            var state = DayState();
            state.Residents[0].ConsecutiveWorkDays = 2;
            Assign(state, 0, "well", 3);

            var forecast = ActivityRules.ForecastTonight(state, state.Residents[0]);

            Assert.IsTrue(forecast.Any(f => f.Status.Id == StatusIds.Fatigue && !f.Removes));
        }

        [Test]
        public void ForecastTonight_RestRemovesFatigueAndGivesRested()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], Status(state, StatusIds.Fatigue), false);
            Assign(state, 0, AssignmentPlan.RestId, 1);

            var forecast = ActivityRules.ForecastTonight(state, state.Residents[0]);

            Assert.IsTrue(forecast.Any(f => f.Status.Id == StatusIds.Fatigue && f.Removes));
            Assert.IsTrue(forecast.Any(f => f.Status.Id == StatusIds.Rested && !f.Removes));
        }

        [Test]
        public void ForecastTonight_NoRestedWhenHungryTonight()
        {
            var state = DayState(food: 0);
            Assign(state, 0, AssignmentPlan.RestId, 1);

            Assert.IsFalse(ActivityRules.ForecastTonight(state, state.Residents[0]).Any(f => f.Status.Id == StatusIds.Rested));
        }

        // Najważniejszy test: przez 12 dni i różne plany przewidywanie zgadza się z prawdziwym wieczorem
        // (dla statusów pewnych; ryzyko jest wyłączone przez FakeRandom).
        [Test]
        public void ForecastTonight_MatchesRealEvening_OverManyDays()
        {
            var state = DayState();
            string[][] plans =
            {
                new[] { "well", "well", "well" },
                new[] { "farm", "farm", "farm" },
                new[] { "well", "well", AssignmentPlan.RestId },
                new[] { AssignmentPlan.RestId, AssignmentPlan.RestId, AssignmentPlan.RestId },
                new[] { "well", "farm", "well" },
            };

            for (int day = 0; day < 12; day++)
            {
                for (int id = 0; id < state.ResidentCount; id++)
                {
                    string[] plan = plans[(id + day / 3) % plans.Length];
                    foreach (string target in plan)
                    {
                        if (AssignmentRules.CanAssignAny(state, id, target))
                            TestHelpers.Assign(state, id, target);
                    }
                }

                var expected = state.Residents.ToDictionary(r => r.Id, r => ActivityRules.ForecastTonight(state, r));
                PhaseSystem.NextPhase(state); // Wieczór

                foreach (Resident resident in state.Residents)
                {
                    foreach (StatusForecast forecast in expected[resident.Id])
                    {
                        string where = $"dzien {day + 1}, {resident.Name}, {forecast.Status.Id}";
                        if (forecast.Removes)
                            Assert.IsFalse(StatusRules.Has(resident, forecast.Status.Id), where);
                        else
                            Assert.IsTrue(StatusRules.Has(resident, forecast.Status.Id), where);
                    }

                    var granted = state.RecentStatusChanges
                        .Where(c => c.ResidentId == resident.Id && c.Kind != StatusChangeKind.Ended)
                        .Select(c => c.Status.Id)
                        .Where(id => id != StatusIds.Hunger && id != StatusIds.Thirst);
                    foreach (string id in granted)
                        Assert.IsTrue(expected[resident.Id].Any(f => f.Status.Id == id && !f.Removes),
                            $"dzien {day + 1}, {resident.Name}: {id} nieprzewidziany");
                }

                PhaseSystem.NextPhase(state); // Poranek
                PhaseSystem.NextPhase(state); // Dzień
            }
        }

        [TestCase(true, 2, 3)]
        [TestCase(false, 2, 0)]
        public void WorkStreakAfterToday(bool fullWorkDay, int before, int expected)
        {
            var resident = new Resident(0, "A", null) { ConsecutiveWorkDays = before };

            Assert.AreEqual(expected, ActivityRules.WorkStreakAfterToday(resident, fullWorkDay));
        }

        [TestCase(2, 0, true)]
        [TestCase(1, 0, false)]
        [TestCase(2, 1, false)]
        public void ExhaustionDue(int fatigueDays, int rest, bool expected)
        {
            var state = TestHelpers.MakeState();

            Assert.AreEqual(expected, ActivityRules.ExhaustionDue(state.Config, fatigueDays, rest));
        }

        // ---------- Zmiany statusów do raportu ----------

        [Test]
        public void RecentStatusChanges_RecordsGrantEndAndEscalation_ClearedEachEvening()
        {
            var state = DayState();
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, Status(state, StatusIds.Fatigue), false);
            StatusSystem.Escalate(state, resident, StatusIds.Fatigue, Status(state, StatusIds.Exhaustion));
            StatusSystem.Remove(state, resident, StatusIds.Exhaustion);

            CollectionAssert.AreEqual(
                new[] { StatusChangeKind.Granted, StatusChangeKind.Escalated, StatusChangeKind.Ended },
                state.RecentStatusChanges.Select(c => c.Kind));
            Assert.AreEqual(StatusIds.Fatigue, state.RecentStatusChanges[1].PreviousStatus.Id);

            PhaseSystem.NextPhase(state); // Wieczór: lista od nowa
            Assert.IsFalse(state.RecentStatusChanges.Any(c => c.Kind == StatusChangeKind.Escalated));
        }

        [Test]
        public void RecentStatusChanges_RefreshOfPositiveIsNotANewChange()
        {
            var state = DayState();
            StatusSystem.Grant(state, state.Residents[0], Status(state, StatusIds.Rested), false);
            StatusSystem.Grant(state, state.Residents[0], Status(state, StatusIds.Rested), false);

            Assert.AreEqual(1, state.RecentStatusChanges.Count);
        }
    }
}
