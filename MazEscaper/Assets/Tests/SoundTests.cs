using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UnityEditor;
using World;

namespace Tests
{
    // Co słychać: tła według nastroju i odgłosy po zmianie stanu gry.
    public class SoundTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            TestHelpers.SetDice(state, 4);
            return state;
        }

        private static List<SoundCue> After(GameState state, System.Action change)
        {
            var before = new SoundMoment(state);
            change();
            return new SoundMoment(state).Since(before);
        }

        // ---------- odgłosy ----------

        [Test]
        public void NothingChanged_Silence()
        {
            CollectionAssert.IsEmpty(After(DayState(), () => { }));
        }

        [Test]
        public void Die_SoundsWhenPlacedNotWhenTakenBack()
        {
            GameState state = DayState();
            int id = state.Residents[0].Id;
            CollectionAssert.AreEqual(new[] { SoundCue.DiePlaced }, After(state, () => state.Assignments.Add(id, 0, "farm")));
            CollectionAssert.IsEmpty(After(state, () => state.Assignments.Clear()));
        }

        [Test]
        public void NewDay_OnlyDiceRoll()
        {
            GameState state = DayState();
            CollectionAssert.AreEqual(new[] { SoundCue.DiceRolled }, After(state, () => state.CurrentDay++));
        }

        [Test]
        public void ReadyPart_SoundsOnceInTheEvening()
        {
            GameState state = DayState();
            CollectionAssert.AreEqual(new[] { SoundCue.ItemReady }, After(state, () => { state.CraftedPartId = "wire"; state.Phase = Phase.Evening; }));
            CollectionAssert.IsEmpty(After(state, () => { }));
        }

        [TestCase(GameOutcome.Escaped, SoundCue.Escaped)]
        [TestCase(GameOutcome.LabyrinthClosed, SoundCue.Lost)]
        [TestCase(GameOutcome.AllDead, SoundCue.Lost)]
        public void End_SilencesOtherCues(GameOutcome outcome, SoundCue expected)
        {
            GameState state = DayState();
            CollectionAssert.AreEqual(new[] { expected }, After(state, () => { state.CurrentDay++; state.Outcome = outcome; }));
        }

        [Test]
        public void Crew_StepsOnlyWhenAway()
        {
            GameState state = DayState();
            var plan = new ExpeditionPlan(MissionType.Mapping, 1, new[] { state.Residents[0].Id });
            state.Expeditions.Add(new Expedition(1, plan, ExpeditionRules.Estimate(state, plan), new EquipmentItem[0]));
            int departure = state.Expeditions[0].DepartureDay;
            state.CurrentDay = departure - 1;
            CollectionAssert.DoesNotContain(After(state, () => state.Phase = Phase.Evening), SoundCue.CrewMarched);
            CollectionAssert.Contains(After(state, () => { state.CurrentDay = departure; state.Phase = Phase.Day; }), SoundCue.CrewMarched);
        }

        [Test]
        public void Bank_EveryCueAndLoopHasFile()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/World/Sound/SoundBank.asset");
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                Assert.IsNotNull(bank.Find(cue), cue.ToString());
                CollectionAssert.AllItemsAreNotNull(bank.Find(cue).Clips, cue.ToString());
            }
            foreach (SoundLoop loop in bank.Loops)
                Assert.IsNotNull(loop.Clip);
        }

        [Test]
        public void Bank_EventLoops_UseExistingEvents()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/World/Sound/SoundBank.asset");
            var events = GameContent.CreatePrototype().Events;
            foreach (SoundLoop loop in bank.Loops)
            {
                if (!string.IsNullOrEmpty(loop.When.EventId))
                    Assert.IsTrue(System.Linq.Enumerable.Any(events, item => item.Id == loop.When.EventId), loop.When.EventId);
            }
        }

        // ---------- tła ----------

        [Test]
        public void Loop_PlaysOnlyInItsTimeAndPlace()
        {
            var loop = new SoundLoop { When = new MoodCondition { Times = DayTime.Evening }, Where = SoundPlaces.Settlement, Volume = 0.6f };
            var evening = new Mood(DayTime.Evening, 0, new string[0]);
            Assert.AreEqual(0.6f, loop.VolumeIn(evening, SoundPlaces.Settlement));
            Assert.AreEqual(0, loop.VolumeIn(evening, SoundPlaces.Labyrinth));
            Assert.AreEqual(0, loop.VolumeIn(new Mood(DayTime.Day, 0, new string[0]), SoundPlaces.Settlement));
        }

        [Test]
        public void DreadLoop_LouderEachDay()
        {
            var loop = new SoundLoop { Volume = 0.8f, GrowsWithDread = true };
            Assert.AreEqual(0, loop.VolumeIn(new Mood(DayTime.Day, 0, new string[0]), SoundPlaces.Settlement));
            Assert.AreEqual(0.4f, loop.VolumeIn(new Mood(DayTime.Day, 0.5f, new string[0]), SoundPlaces.Labyrinth), 0.001f);
        }

        [TestCase(0, 0)]
        [TestCase(50, 0.25f)]
        [TestCase(100, 1)]
        public void Loudness_FollowsCurve(int percent, float expected)
        {
            Assert.AreEqual(expected, SoundDirector.Loudness(percent), 0.001f);
        }
    }
}
