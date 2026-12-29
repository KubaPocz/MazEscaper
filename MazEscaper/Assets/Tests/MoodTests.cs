using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using World;

namespace Tests
{
    // Nastrój osady: pora dnia, wydarzenia i gasnące ostatnie dni.
    public class MoodTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.ClosingDaysLeft = 30;
            TestHelpers.SetDice(state, 4);
            return state;
        }

        private static void AddEvent(GameState state, string id, int startDay)
        {
            state.SettlementEvents.Add(new SettlementEvent(GameContent.CreatePrototype().FindEvent(id), startDay, 1));
        }

        private static MoodPalette Palette()
        {
            return AssetDatabase.LoadAssetAtPath<MoodPalette>("Assets/World/Atmosphere/MoodPalette.asset");
        }

        private static float SunOf(DayTime time, float dread = 0, params string[] events)
        {
            return Palette().Of(new Mood(time, dread, events), 0).SunPower;
        }

        // ---------- pora ----------

        [Test]
        public void Morning_LastsUntilFirstDie()
        {
            GameState state = DayState();
            Assert.AreEqual(DayTime.Morning, MoodRules.Of(state).Time);
            state.Assignments.Add(state.Residents[0].Id, 0, AssignmentPlan.RestId);
            Assert.AreEqual(DayTime.Day, MoodRules.Of(state).Time);
        }

        [Test]
        public void EveningPhase_IsEvening()
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            Assert.AreEqual(DayTime.Evening, MoodRules.Of(state).Time);
        }

        [TestCase(GameOutcome.Escaped, DayTime.Escaped)]
        [TestCase(GameOutcome.LabyrinthClosed, DayTime.Trapped)]
        [TestCase(GameOutcome.AllDead, DayTime.Trapped)]
        public void AfterGame_OnlyOutcomeCounts(GameOutcome outcome, DayTime expected)
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            state.ClosingDaysLeft = 0;
            AddEvent(state, "rats", state.CurrentDay);
            state.Outcome = outcome;
            Mood mood = MoodRules.Of(state);
            Assert.AreEqual(expected, mood.Time);
            Assert.AreEqual(0, mood.Dread);
            Assert.IsFalse(mood.Has("rats"));
        }

        // ---------- wydarzenia i koniec ----------

        [Test]
        public void Events_OnlyActiveToday()
        {
            GameState state = DayState();
            AddEvent(state, "rats", state.CurrentDay);
            AddEvent(state, "drought", state.CurrentDay + 1);
            Mood mood = MoodRules.Of(state);
            Assert.IsTrue(mood.Has("rats"));
            Assert.IsFalse(mood.Has("drought"));
        }

        [TestCase(30, 0f)]
        [TestCase(11, 0f)]
        [TestCase(10, 0.1f)]
        [TestCase(6, 0.5f)]
        [TestCase(1, 1f)]
        [TestCase(0, 1f)]
        public void Dread_GrowsOverLastTenDays(int daysLeft, float expected)
        {
            Assert.AreEqual(expected, MoodRules.DreadOf(daysLeft), 0.001f);
        }

        // ---------- warunek efektu ----------

        [Test]
        public void Condition_NeedsTimeEventAndDread()
        {
            var condition = new MoodCondition { Times = DayTime.Day | DayTime.Evening, EventId = "rats", MinDread = 0.5f };
            Assert.IsTrue(condition.Fits(new Mood(DayTime.Evening, 0.5f, new[] { "rats" })));
            Assert.IsFalse(condition.Fits(new Mood(DayTime.Morning, 0.5f, new[] { "rats" })));
            Assert.IsFalse(condition.Fits(new Mood(DayTime.Day, 0.4f, new[] { "rats" })));
            Assert.IsFalse(condition.Fits(new Mood(DayTime.Day, 0.5f, new[] { "frost" })));
        }

        // ---------- wygląd ----------

        [Test]
        public void Palette_EveningDarkerThanDay_LastDaysToo()
        {
            Assert.Less(SunOf(DayTime.Evening), SunOf(DayTime.Day));
            Assert.Less(SunOf(DayTime.Day, 1), SunOf(DayTime.Day, 0.5f));
            Assert.Less(SunOf(DayTime.Day, 0.5f), SunOf(DayTime.Day));
        }

        [Test]
        public void Palette_EventsUseIdsFromContent()
        {
            GameContent content = GameContent.CreatePrototype();
            SerializedProperty events = new SerializedObject(Palette()).FindProperty("events");
            Assert.Greater(events.arraySize, 0);
            for (int i = 0; i < events.arraySize; i++)
                Assert.IsNotNull(content.FindEvent(events.GetArrayElementAtIndex(i).FindPropertyRelative("EventId").stringValue));
        }

        // Nad labiryntem pomarańczowy znaczy "pasuje do wskazówek", więc światło poranka tam nie sięga.
        [Test]
        public void Palette_MorningOverLabyrinth_IsDayLight()
        {
            var events = new List<string>();
            Assert.AreEqual(Palette().Of(new Mood(DayTime.Day, 0, events), 1).SunColor, Palette().Of(new Mood(DayTime.Morning, 0, events), 1).SunColor);
        }

        // ---------- cień labiryntu ----------

        [TestCase(30, 0f)]
        [TestCase(1, 1f)]
        [TestCase(0, 1f)]
        public void Shadow_GrowsFromFirstToLastDay(int daysLeft, float expected)
        {
            Assert.AreEqual(expected, MoodRules.ShadowOf(daysLeft, 30), 0.001f);
            Assert.Greater(MoodRules.ShadowOf(14, 30), MoodRules.ShadowOf(15, 30));
        }

        [TestCase(DayTime.Morning)]
        [TestCase(DayTime.Day)]
        [TestCase(DayTime.Evening)]
        public void Shadow_ComesCloserEveryDayAndInTheEvening(DayTime time)
        {
            Assert.Less(EdgeOf(time, 0.5f), EdgeOf(time, 0));
            Assert.Less(EdgeOf(time, 1), EdgeOf(time, 0.5f));
            Assert.LessOrEqual(EdgeOf(DayTime.Evening, 0.5f), EdgeOf(time, 0.5f));
        }

        [Test]
        public void Shadow_GoneAfterEscape_EverywhereWhenTrapped()
        {
            Assert.AreEqual(ShadowRules.Nowhere, EdgeOf(DayTime.Escaped, 1));
            Assert.AreEqual(ShadowRules.Everywhere, EdgeOf(DayTime.Trapped, 0));
        }

        private static float EdgeOf(DayTime time, float shadow)
        {
            return ShadowRules.EdgeOf(new Mood(time, 0, new string[0], shadow));
        }

        // Osada jest mroczna także w dzień, ale nad labiryntem kolory stref muszą być czytelne.
        [Test]
        public void Palette_DayOverLabyrinth_IsBrighterThanOverSettlement()
        {
            var day = new Mood(DayTime.Day, 0, new string[0]);
            Assert.Greater(Palette().Of(day, 1).SunPower, Palette().Of(day, 0).SunPower);
            Assert.Greater(Palette().Of(day, 1).Saturation, Palette().Of(day, 0).Saturation);
        }

        [Test]
        public void Palette_DuskOverLabyrinth_IsAlreadyEvening()
        {
            LightLook evening = Palette().Of(new Mood(DayTime.Evening, 0, new string[0]), 1);
            Assert.AreEqual(evening.SunColor, Palette().Dusk(1).SunColor);
            Assert.AreNotEqual(evening.SunColor, Palette().Dusk(0).SunColor);
        }

        [Test]
        public void Look_YawTurnsShorterWay()
        {
            LightLook look = LightLook.Lerp(new LightLook { SunYaw = 350 }, new LightLook { SunYaw = 10 }, 0.5f);
            Assert.AreEqual(0, Mathf.DeltaAngle(look.SunYaw, 0), 0.01f);
        }
    }
}
