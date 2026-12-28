using Core;
using NUnit.Framework;

namespace Tests
{
    // Przebieg dnia: gra zaczyna się dniem, po nim wieczór, a nowy dzień zaczyna się bez osobnej fazy poranka.
    public class PhaseSystemTests
    {
        private static GameState NewGame()
        {
            var state = new GameState(new GameConfig(), new SeededRandom(42));
            state.StartingKits.Clear();
            return state;
        }

        private static void Advance(GameState state, int phases)
        {
            for (int i = 0; i < phases; i++)
                new AdvancePhaseCommand().Execute(state);
        }

        [Test]
        public void NewGame_StartsWithDayOne_AndDiceRolled()
        {
            GameState state = NewGame();
            Assert.AreEqual(Phase.Day, state.Phase);
            Assert.AreEqual(1, state.CurrentDay);
            Assert.Greater(state.Dice.Count(state.Residents[0].Id), 0);
        }

        [Test]
        public void Day_Advances_ToEveningOfTheSameDay()
        {
            GameState state = NewGame();
            Advance(state, 1);
            Assert.AreEqual(Phase.Evening, state.Phase);
            Assert.AreEqual(1, state.CurrentDay);
        }

        [Test]
        public void Evening_Advances_StraightToNextDay()
        {
            GameState state = NewGame();
            Advance(state, 2);
            Assert.AreEqual(Phase.Day, state.Phase);
            Assert.AreEqual(2, state.CurrentDay);
        }

        [Test]
        public void NewDay_ClearsPlanAndRollsDice()
        {
            GameState state = NewGame();
            TestHelpers.AddDie(state, 0, "farm");
            state.Portion = FoodPortion.Modest;
            Advance(state, 1);
            state.Dice.Clear();

            Advance(state, 1);

            Assert.AreEqual(0, state.Assignments.Entries.Count);
            Assert.AreEqual(FoodPortion.Normal, state.Portion);
            Assert.Greater(state.Dice.Count(state.Residents[0].Id), 0);
        }
    }
}
