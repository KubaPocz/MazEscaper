using Core;
using NUnit.Framework;

namespace Tests
{
    // Zagrożenia z GDD 4.9, 5.8: Pragnienie -> Choroba, Zmęczenie w wyprawie. Stres i Konflikt: StressTests.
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
