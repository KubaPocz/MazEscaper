using Core;
using NUnit.Framework;

namespace Tests
{
    // Zagrożenia z GDD 4.9, 5.8, 5.9: Pragnienie -> Choroba, Strach, Konflikt w osadzie, Zmęczenie w wyprawie.
    public class ThreatTests
    {
        private static GameState MakeState(bool chance)
        {
            return TestHelpers.MakeState(random: new FakeRandom { ChanceResult = chance });
        }

        private static void Give(GameState state, int residentId, string statusId)
        {
            StatusSystem.Grant(state, state.Residents[residentId], state.Content.FindStatus(statusId), false);
        }

        [Test]
        public void Thirst_EachEveningRollsSickness()
        {
            GameState state = MakeState(true);
            Give(state, 0, StatusIds.Thirst);

            StatusSystem.RollCausedStatuses(state);

            Assert.IsTrue(StatusRules.Has(state.Residents[0], "sickness"));
            CollectionAssert.Contains(((FakeRandom)state.Random).ChanceRequests, 0.25f);
            Assert.IsFalse(StatusRules.Has(state.Residents[1], "sickness"), "bez Pragnienia nie ma rzutu");
        }

        [Test]
        public void Thirst_FailedRoll_NoSickness()
        {
            GameState state = MakeState(false);
            Give(state, 0, StatusIds.Thirst);

            StatusSystem.RollCausedStatuses(state);

            Assert.IsFalse(StatusRules.Has(state.Residents[0], "sickness"));
        }

        [TestCase(0, 80)]
        [TestCase(1, 80)]
        [TestCase(3, 40)]
        [TestCase(4, 20)]
        [TestCase(5, 20)]
        public void FearChance_DependsOnMorale(int morale, int expected)
        {
            GameState state = MakeState(false);
            state.Morale = morale;

            Assert.AreEqual(expected, FearRules.ChancePercent(state, 40));
        }

        [Test]
        public void Fear_LowersMorale_AndBlocksExpedition()
        {
            GameState state = MakeState(false);
            int before = state.Morale;

            Give(state, 0, StatusIds.Fear);

            Assert.AreEqual(before - 1, state.Morale);
            Assert.IsTrue(StatusRules.Find(state.Residents[0], StatusIds.Fear).Definition.BlocksExpedition);
        }

        [Test]
        public void CompanionDeath_CanFrightenSurvivors_MoraleCrashes()
        {
            GameState state = MakeState(true);
            Resident dead = state.Residents[0];

            MortalitySystem.Kill(state, dead, "test");

            foreach (Resident survivor in state.Residents)
                Assert.IsTrue(StatusRules.Has(survivor, StatusIds.Fear), survivor.Name);
            Assert.AreEqual(state.Config.MinMorale, state.Morale);
        }

        [Test]
        public void Quarrel_PairCannotWorkOnTheSamePosition()
        {
            GameState state = MakeState(false);
            SettlementEventSystem.Schedule(state, state.Content.FindEvent("quarrel"));
            Resident first = state.Residents[0];
            Resident second = state.Residents[1];
            Assert.AreEqual(second.Id.ToString(), StatusRules.Find(first, "conflict").TargetId);
            Assert.AreEqual(first.Id.ToString(), StatusRules.Find(second, "conflict").TargetId);

            state.Phase = Phase.Day;
            TestHelpers.Assign(state, first.Id, "farm");

            Assert.AreEqual(AssignBlockReason.ConflictWithPartner, AssignmentRules.BlockReasonAny(state, second.Id, "farm"));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, second.Id, "well"));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, second.Id, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, state.Residents[2].Id, "farm"));
        }

        [Test]
        public void Quarrel_OnlyWithLowMoraleOrShortage()
        {
            GameState state = MakeState(false);
            SettlementEventDefinition quarrel = state.Content.FindEvent("quarrel");
            state.Morale = 3;
            Assert.IsFalse(SettlementEventRules.IsConditionMet(state, quarrel));

            state.Morale = state.Config.ConflictMoraleMax;
            Assert.IsTrue(SettlementEventRules.IsConditionMet(state, quarrel));
        }

        [Test]
        public void FatiguedMembers_LowerExpeditionChance()
        {
            GameState state = MakeState(false);
            Assert.AreEqual(0, StatusRules.ExpeditionChancePenaltyPercent(state, new[] { 0, 1 }));

            Give(state, 0, StatusIds.Fatigue);
            Give(state, 1, StatusIds.Fatigue);

            Assert.AreEqual(20, StatusRules.ExpeditionChancePenaltyPercent(state, new[] { 0, 1 }));
            Assert.AreEqual(10, StatusRules.ExpeditionChancePenaltyPercent(state, new[] { 0, 2 }));
        }
    }
}
