using Core;
using NUnit.Framework;

namespace Tests
{
    // Morale z braków i spokoju (GDD 4.5, 5.9). Treść bez wydarzeń i statusów z czynności (sama ekonomia).
    public class MoraleTests
    {
        private static GameState MakeState(int food, int water)
        {
            return TestHelpers.MakeState(food, water, random: new FakeRandom(), content: TestHelpers.EconomyContent());
        }

        private static void LiveDay(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        [Test]
        public void ShortageEvening_LowersMorale_AndResetsCalm()
        {
            GameState state = MakeState(0, 400);
            state.MoraleCalmDays = 2;

            LiveDay(state);

            Assert.AreEqual(state.Config.StartingMorale - state.Config.MoraleLossOnShortage, state.Morale);
            Assert.AreEqual(0, state.MoraleCalmDays);
        }

        [Test]
        public void CalmEvenings_RebuildMorale()
        {
            GameState state = MakeState(400, 400);
            state.Morale = 1;

            LiveDay(state);
            LiveDay(state);
            Assert.AreEqual(1, state.Morale);
            LiveDay(state);

            Assert.AreEqual(2, state.Morale);
            Assert.AreEqual(0, state.MoraleCalmDays);
        }

        [Test]
        public void CalmEvenings_DoNotRaiseMoraleAboveStart()
        {
            GameState state = MakeState(400, 400);
            state.Morale = state.Config.StartingMorale;

            for (int day = 0; day < 6; day++)
                LiveDay(state);

            Assert.AreEqual(state.Config.StartingMorale, state.Morale);
        }

        [Test]
        public void Morale_NeverBelowMinimum()
        {
            GameState state = MakeState(0, 0);
            state.Morale = state.Config.MinMorale;

            LiveDay(state);

            Assert.AreEqual(state.Config.MinMorale, state.Morale);
        }

        [Test]
        public void LowMorale_NobodyGoesToTheLabyrinth()
        {
            GameState state = TestHelpers.MakeState(400, 400, random: new FakeRandom(), content: TestHelpers.EconomyContent(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            var plan = new ExpeditionPlan(MissionType.Mapping, new GridPosition(2, 1), new[] { 0, 1 });
            Assert.AreEqual(ExpeditionBlockReason.None, ExpeditionRules.Estimate(state, plan).BlockReason);

            state.Morale = state.Config.MoraleRefusesExpeditions;

            Assert.AreEqual(ExpeditionBlockReason.LowMorale, ExpeditionRules.Estimate(state, plan).BlockReason);
        }
    }
}
