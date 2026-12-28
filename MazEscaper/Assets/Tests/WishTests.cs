using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Pragnienia osadników (GDD 5.10): rozdanie, postęp każdego rodzaju, jednorazowa ulga i stały przerzut.
    public class WishTests
    {
        private const int Near = TestHelpers.Near;
        private const int Outer = TestHelpers.Outer;

        private static GameState DayState(string wishId, Landmark landmark = Landmark.None, IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(food: 300, water: 300, random: random ?? new FakeRandom(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Residents[0].Wish = new ResidentWish(state.Content.FindWish(wishId), landmark);
            state.Residents[0].Stress = 50;
            return state;
        }

        private static ResidentWish Wish(GameState state)
        {
            return state.Residents[0].Wish;
        }

        private static void Evening(GameState state)
        {
            state.Phase = Phase.Evening;
            EveningPhaseSystem.ApplyPhase(state);
            state.Phase = Phase.Day;
        }

        private static void DayWith(GameState state, string targetId)
        {
            state.Assignments.Clear();
            TestHelpers.AddDie(state, 0, targetId);
            Evening(state);
        }

        private static void Return(GameState state, int target, bool night = false, bool turnedBack = false, bool wounded = false)
        {
            var plan = new ExpeditionPlan(MissionType.Mapping, target, new[] { 0, 1 });
            var expedition = new Expedition(1, plan, new ExpeditionEstimate(ExpeditionBlockReason.None, days: night ? 2 : 1, departureDay: 1), new EquipmentItem[0])
            {
                TurnedBack = turnedBack
            };
            if (wounded)
                StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Wounded), false);
            WishSystem.CrewReturned(state, expedition, new[] { state.Residents[0], state.Residents[1] });
        }

        [Test]
        public void NewGame_EveryoneHasDifferentWish_LandmarkIsOnMap()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var state = new GameState(new GameConfig(), new SeededRandom(seed));
                Assert.AreEqual(state.Residents.Count, state.Residents.Select(r => r.Wish.Definition.Id).Distinct().Count(), $"seed {seed}");
                foreach (ResidentWish wish in state.Residents.Select(r => r.Wish))
                {
                    Assert.AreEqual(wish.Definition.Kind == WishKind.SeeLandmark, wish.Landmark != Landmark.None);
                    Assert.IsTrue(wish.Landmark == Landmark.None || state.Labyrinth.All.Any(s => s.Landmark == wish.Landmark));
                }
            }
        }

        [Test]
        public void Fulfilled_RelievesStressOnce_GivesRerollEveryMorning()
        {
            GameState state = DayState("make_item");
            WishSystem.ItemMade(state, state.Residents[1]);
            Assert.IsFalse(Wish(state).IsFulfilled, "przedmiot zrobił ktoś inny");

            WishSystem.ItemMade(state, state.Residents[0]);
            WishSystem.ItemMade(state, state.Residents[0]);
            Assert.IsTrue(Wish(state).IsFulfilled);
            Assert.AreEqual(50 - state.Config.StressReliefWish, state.Residents[0].Stress);
            Assert.AreEqual(1, state.Chronicle.Count(entry => entry.Kind == ChronicleKind.WishFulfilled && entry.ResidentId == 0));

            Assert.AreEqual(state.Config.WishRerolls, WishRules.ExtraRerolls(state.Config, state.Residents[0]));
            Assert.AreEqual(0, WishRules.ExtraRerolls(state.Config, state.Residents[1]));
            DiceSystem.RollMorning(state);
            Assert.AreEqual(state.Config.WishRerolls, state.Dice.Of(0).RerollsLeft);
        }

        [Test]
        public void Feast_CountsLavishPortionsOnly()
        {
            GameState state = DayState("feast");
            Evening(state);
            Assert.AreEqual(0, Wish(state).Progress);
            state.Portion = FoodPortion.Lavish;
            Evening(state);
            state.Portion = FoodPortion.Lavish;
            Evening(state);
            Assert.IsTrue(Wish(state).IsFulfilled);
        }

        [Test]
        public void DaysOff_ThreeDays()
        {
            GameState state = DayState("days_off");
            DayWith(state, AssignmentPlan.RestId);
            Assert.AreEqual(1, Wish(state).Progress);
            DayWith(state, "farm");
            Assert.AreEqual(1, Wish(state).Progress, "dzień pracy się nie liczy");
            DayWith(state, AssignmentPlan.RestId);
            DayWith(state, AssignmentPlan.RestId);
            Assert.IsTrue(Wish(state).IsFulfilled);
        }

        [Test]
        public void LeadTalk_CountsDaysWithTalk()
        {
            GameState state = DayState("lead_talk");
            state.Residents[1].Stress = 60;
            DayWith(state, "talk");
            Assert.AreEqual(1, Wish(state).Progress);
        }

        [Test]
        public void ReachEdge_ThirdRing_NotWhenTurnedBack()
        {
            GameState state = DayState("reach_edge");
            Return(state, Near);
            Return(state, Outer, turnedBack: true);
            Assert.IsFalse(Wish(state).IsFulfilled);
            Return(state, Outer);
            Assert.IsTrue(Wish(state).IsFulfilled);
        }

        [Test]
        public void SeeLandmark_OnlyTheRolledOne()
        {
            GameState state = DayState("see_landmark", Landmark.Statue);
            state.Labyrinth.Get(Near).Landmark = Landmark.Spring;
            state.Labyrinth.Get(Near + 1).Landmark = Landmark.Statue;
            Return(state, Near);
            Assert.IsFalse(Wish(state).IsFulfilled);
            Return(state, Near + 1);
            Assert.IsTrue(Wish(state).IsFulfilled);
        }

        [Test]
        public void SafeNight_NeedsNightAndNoWound()
        {
            GameState state = DayState("safe_night");
            Return(state, Near);
            Return(state, Near, night: true, wounded: true);
            Assert.IsFalse(Wish(state).IsFulfilled);
            state.Residents[0].Statuses.Clear();
            Return(state, Near, night: true, turnedBack: true);
            Assert.IsTrue(Wish(state).IsFulfilled, "noc się liczy, nawet gdy ekipa zawróciła");
        }

        [Test]
        public void FinishBuilding_OnlyPersonWithDieOnLastDay()
        {
            GameState state = DayState("finish_building");
            state.Residents[1].Wish = new ResidentWish(state.Content.FindWish("finish_building"));
            state.Config.ConstructionDice = 1;
            state.Storehouse.Wood.AddResource(300);
            state.Storehouse.Stone.AddResource(300);
            new StartConstructionCommand("rest_corner").Execute(state);
            TestHelpers.Assign(state, 0, "build");
            Evening(state);
            Assert.IsTrue(Wish(state).IsFulfilled);
            Assert.IsFalse(state.Residents[1].Wish.IsFulfilled);
        }

        [Test]
        public void SaveAndLoad_KeepsWishAndProgress()
        {
            GameState state = DayState("days_off", random: new SeededRandom(1));
            state.Residents[1].Wish = new ResidentWish(state.Content.FindWish("see_landmark"), Landmark.Obelisk);
            DayWith(state, AssignmentPlan.RestId);
            SaveData data = SaveMapper.ToData(state);
            GameState loaded = SaveMapper.ToState(data, state.Content);
            Assert.AreEqual(("days_off", 1), (loaded.Residents[0].Wish.Definition.Id, loaded.Residents[0].Wish.Progress));
            Assert.AreEqual(Landmark.Obelisk, loaded.Residents[1].Wish.Landmark);
            Assert.IsNull(loaded.Residents[2].Wish);
        }
    }
}
