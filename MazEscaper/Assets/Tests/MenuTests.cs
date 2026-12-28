using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Menu, ustawienia i samouczek pierwszego dnia.
    public class MenuTests
    {
        private const string TestKey = "MazEscaper.Tests.Settings";

        private static GameState FirstDay()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.StartingKits.Clear();
            state.Phase = Phase.Day;
            state.CurrentDay = 1;
            state.ClosingDaysLeft = 30;
            TestHelpers.SetDice(state, 4);
            return state;
        }

        [TearDown]
        public void CleanUp()
        {
            PlayerPrefs.DeleteKey(TestKey);
        }

        // ---------- menu ----------

        [Test]
        public void SkipMenu_WorksOnce()
        {
            GameLaunch.SkipMenuOnce();
            Assert.IsTrue(GameLaunch.TakeSkipMenu());
            Assert.IsFalse(GameLaunch.TakeSkipMenu());
        }

        [TestCase(16, "Dzień 1, zostało 16 dni")]
        [TestCase(3, "Dzień 1, zostały 3 dni")]
        [TestCase(1, "Dzień 1, został 1 dzień")]
        public void Progress_PlainText(int left, string expected)
        {
            GameState state = FirstDay();
            state.ClosingDaysLeft = left;
            Assert.AreEqual(expected, UiDayText.Progress(state));
        }

        // ---------- ustawienia ----------

        [Test]
        public void Settings_SavedAndLoaded()
        {
            var store = new PlayerPrefsSettingsStore(TestKey);
            store.Save(new GameSettings { Music = 15, FullScreen = false, Quality = PictureQuality.Low, Tutorial = false });
            GameSettings loaded = store.Load();
            Assert.AreEqual(15, loaded.Music);
            Assert.IsFalse(loaded.FullScreen);
            Assert.AreEqual(PictureQuality.Low, loaded.Quality);
            Assert.IsFalse(loaded.Tutorial);
        }

        [TestCase("")]
        [TestCase("to nie jest json")]
        public void Settings_MissingOrBroken_Defaults(string saved)
        {
            PlayerPrefs.SetString(TestKey, saved);
            Assert.AreEqual(new GameSettings().Music, new PlayerPrefsSettingsStore(TestKey).Load().Music);
        }

        [Test]
        public void Settings_FieldFromNewerVersion_KeepsDefault()
        {
            PlayerPrefs.SetString(TestKey, "{\"Music\":10}");
            GameSettings loaded = new PlayerPrefsSettingsStore(TestKey).Load();
            Assert.AreEqual(10, loaded.Music);
            Assert.IsTrue(loaded.Tutorial);
        }

        [Test]
        public void Quality_EveryLevelExistsInProject()
        {
            CollectionAssert.IsSubsetOf(SettingsService.QualityNames, QualitySettings.names);
            Assert.AreEqual(System.Enum.GetValues(typeof(PictureQuality)).Length, SettingsService.QualityNames.Count);
        }

        // Bez tego gra liczy tyle klatek, ile zdoła, i grzeje komputer nawet w menu.
        [Test]
        public void Quality_EveryLevelWaitsForScreen()
        {
            var settings = new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            UnityEditor.SerializedProperty levels = settings.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
            {
                string name = levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                if (SettingsService.QualityNames.Contains(name))
                    Assert.AreEqual(1, levels.GetArrayElementAtIndex(i).FindPropertyRelative("vSyncCount").intValue, name);
            }
        }

        // ---------- samouczek ----------

        [Test]
        public void Tutorial_GoesOnAfterEachAction()
        {
            GameState state = FirstDay();
            var progress = new TutorialProgress();
            progress.Follow(state);
            Assert.AreEqual(TutorialStep.Die, progress.Step);
            state.Assignments.Add(state.Residents[0].Id, 0, "farm");
            progress.Follow(state);
            Assert.AreEqual(TutorialStep.Details, progress.Step);
            progress.SawDetails();
            Assert.AreEqual(TutorialStep.Labyrinth, progress.Step);
            progress.PickedZone();
            Assert.AreEqual(TutorialStep.EndDay, progress.Step);
            state.Phase = Phase.Evening;
            progress.Follow(state);
            Assert.AreEqual(TutorialStep.Report, progress.Step);
        }

        [Test]
        public void Tutorial_OtherActions_DoNotSkipSteps()
        {
            var progress = new TutorialProgress();
            progress.SawDetails();
            progress.PickedZone();
            Assert.AreEqual(TutorialStep.Die, progress.Step);
        }

        [Test]
        public void Tutorial_EveningGoesStraightToReport_NextDayEnds()
        {
            GameState state = FirstDay();
            var progress = new TutorialProgress();
            state.Phase = Phase.Evening;
            progress.Follow(state);
            Assert.AreEqual(TutorialStep.Report, progress.Step);
            state.Phase = Phase.Day;
            state.CurrentDay = 2;
            progress.Follow(state);
            Assert.IsNull(progress.Step);
            state.CurrentDay = 1;
            progress.Follow(state);
            Assert.IsNull(progress.Step);
        }

        [Test]
        public void Tutorial_StartsOnlyInRunningFirstDay()
        {
            GameState state = FirstDay();
            Assert.IsTrue(TutorialProgress.CanStart(state));
            state.StartingKits.Add("rope");
            Assert.IsFalse(TutorialProgress.CanStart(state));
            state.StartingKits.Clear();
            state.CurrentDay = 2;
            Assert.IsFalse(TutorialProgress.CanStart(state));
        }

        [Test]
        public void Tutorial_EveryStepHasOwnText()
        {
            var steps = System.Enum.GetValues(typeof(TutorialStep)).Cast<TutorialStep>().ToList();
            Assert.AreEqual(steps.Count, steps.Select(TutorialText.Title).Distinct().Count());
            Assert.AreEqual(steps.Count, steps.Select(TutorialText.Body).Distinct().Count());
        }

        // ---------- miejsce podpowiedzi ----------

        [Test]
        public void Hint_StandsBesideTarget()
        {
            var screen = new Rect(0, 0, 1000, 800);
            var target = new Rect(400, 400, 100, 50);
            Assert.AreEqual(new Vector2(450, 510), TutorialPlacement.Beside(target, new Vector2(200, 100), Vector2.up, 10, screen));
            Assert.AreEqual(new Vector2(290, 425), TutorialPlacement.Beside(target, new Vector2(200, 100), Vector2.left, 10, screen));
        }

        [Test]
        public void Hint_StaysOnScreen()
        {
            var screen = new Rect(0, 0, 1000, 800);
            Vector2 center = TutorialPlacement.Beside(new Rect(980, 780, 20, 20), new Vector2(200, 100), Vector2.up, 10, screen);
            Assert.AreEqual(new Vector2(900, 750), center);
        }
    }
}
