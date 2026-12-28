using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Kartki poprzedniej osady (GDD 8.2) i kronika gry (GDD 8.3).
    public class DiaryTests
    {
        private static GameState Generated(int seed)
        {
            return new GameState(new GameConfig(), new SeededRandom(seed));
        }

        [Test]
        public void Content_EveryLandmarkHasPage()
        {
            GameContent content = GameContent.CreatePrototype();
            foreach (Landmark landmark in System.Enum.GetValues(typeof(Landmark)))
                Assert.AreEqual(landmark != Landmark.None, content.FindPage(landmark) != null, landmark.ToString());
        }

        [Test]
        public void Find_PageRemembersClueAndHowMuchItNarrowed()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                GameState state = Generated(seed);
                Sector landmark = state.Labyrinth.All.First(s => s.Landmark != Landmark.None);
                landmark.State = SectorState.Mapped;
                Clue clue = DiarySystem.Find(state, landmark);

                FoundPage page = state.Pages.Single();
                Assert.AreSame(clue, page.Clue);
                Assert.AreEqual(landmark.Landmark, page.Landmark);
                Assert.IsNotNull(clue, $"seed {seed}: pierwszy punkt zawsze coś mówi");
                Assert.Less(page.CandidatesAfter, page.CandidatesBefore, $"seed {seed}");
                Assert.AreEqual(ClueRules.Candidates(state, clue.Goal).Count, page.CandidatesAfter);

                DiarySystem.Find(state, landmark);
                Assert.AreEqual(1, state.Pages.Count, "kartka leży tam raz");
            }
        }

        [Test]
        public void Text_HasClue_OrDropsItsLine()
        {
            GameState state = Generated(1);
            Sector landmark = state.Labyrinth.All.First(s => s.Landmark != Landmark.None);
            Clue clue = DiarySystem.Find(state, landmark);
            foreach (DiaryPageDefinition page in state.Content.Pages)
            {
                string with = DiaryWords.Text(state.Labyrinth, page, clue);
                string without = DiaryWords.Text(state.Labyrinth, page, null);
                StringAssert.Contains(ClueWords.Text(state.Labyrinth, clue), with);
                StringAssert.DoesNotContain("{", with + without);
                Assert.AreEqual(with.Split('\n').Length - 1, without.Split('\n').Length, page.Landmark.ToString());
                StringAssert.DoesNotContain("\n\n", without);
            }
        }

        [Test]
        public void ReadPage_MarksIt_UnknownPageThrows()
        {
            GameState state = Generated(1);
            Sector landmark = state.Labyrinth.All.First(s => s.Landmark != Landmark.None);
            Assert.Throws<System.InvalidOperationException>(() => new ReadPageCommand(landmark.Landmark).Execute(state));
            DiarySystem.Find(state, landmark);
            Assert.IsFalse(state.Pages[0].IsRead);
            new ReadPageCommand(landmark.Landmark).Execute(state);
            Assert.IsTrue(state.Pages[0].IsRead);
        }

        [Test]
        public void SaveAndLoad_KeepsPagesAndChronicle()
        {
            GameState state = Generated(3);
            Sector landmark = state.Labyrinth.All.First(s => s.Landmark != Landmark.None);
            DiarySystem.Find(state, landmark);
            state.Pages.Add(new FoundPage(Landmark.None, 4, null, 0, 0, true));
            ChronicleSystem.Add(state, ChronicleKind.Died, state.Residents[2], "Pragnienie");
            ChronicleSystem.Add(state, ChronicleKind.ExitFound);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            Assert.AreSame(loaded.Clues[0], loaded.Pages[0].Clue);
            Assert.AreEqual((state.Pages[0].Landmark, state.Pages[0].Day, state.Pages[0].CandidatesBefore, state.Pages[0].CandidatesAfter, false),
                (loaded.Pages[0].Landmark, loaded.Pages[0].Day, loaded.Pages[0].CandidatesBefore, loaded.Pages[0].CandidatesAfter, loaded.Pages[0].IsRead));
            Assert.IsNull(loaded.Pages[1].Clue);
            Assert.IsTrue(loaded.Pages[1].IsRead);
            Assert.AreEqual((ChronicleKind.Died, (int?)2, "Pragnienie"), (loaded.Chronicle[0].Kind, loaded.Chronicle[0].ResidentId, loaded.Chronicle[0].Detail));
            Assert.IsNull(loaded.Chronicle[1].ResidentId);
        }

        [Test]
        public void Chronicle_WoundsDaysOffAndShortages()
        {
            GameState state = TestHelpers.MakeState(food: 0, water: 200, random: new FakeRandom(), content: TestHelpers.WoundContent("none"));
            state.Phase = Phase.Day;
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Wounded), false);
            TestHelpers.AddDie(state, 1, "well");
            TestHelpers.AddDie(state, 2, AssignmentPlan.RestId);
            state.Phase = Phase.Evening;
            EveningPhaseSystem.ApplyPhase(state);

            Assert.AreEqual(1, state.Chronicle.Count(e => e.Kind == ChronicleKind.Wounded && e.ResidentId == 0 && e.Detail == StatusIds.Wounded));
            Assert.AreEqual(1, state.Chronicle.Count(e => e.Kind == ChronicleKind.FoodShortage));
            Assert.AreEqual(0, state.Chronicle.Count(e => e.Kind == ChronicleKind.WaterShortage));
            CollectionAssert.AreEqual(new int?[] { 2 }, state.Chronicle.Where(e => e.Kind == ChronicleKind.DayOff).Select(e => e.ResidentId));
        }
    }
}
