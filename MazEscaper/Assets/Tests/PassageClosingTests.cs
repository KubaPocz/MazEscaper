using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Zamykanie przejść (GDD 6.4). Labirynt otwarty: Komora 3A, Wyjście 3G po drugiej stronie.
    public class PassageClosingTests
    {
        private const int ExitAt = 19;

        private static GameState EveningState(int day, Labyrinth labyrinth = null)
        {
            GameState state = TestHelpers.MakeState(400, 400, random: new FakeRandom(), content: TestHelpers.NoEventsContent(),
                labyrinth: labyrinth ?? TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            state.CurrentDay = day;
            state.Labyrinth.Get(TestHelpers.Outer).Location = SectorLocation.MechanismChamber;
            state.Labyrinth.Get(TestHelpers.Outer).HasEscapeElement = true;
            state.Labyrinth.Get(ExitAt).Location = SectorLocation.Exit;
            return state;
        }

        private static void NextEvening(GameState state)
        {
            for (int i = 0; i < 2; i++)
                PhaseSystem.NextPhase(state);
        }

        [Test]
        public void ElementDelivered_AnnouncesForTomorrow_ThenEveryThreeDays()
        {
            GameState state = EveningState(9);
            NextEvening(state);
            Assert.IsNull(state.NextClosing, "bez elementu przed 18. dniem spokoj");

            state.EscapeElementsFound = 1;
            NextEvening(state);
            Assert.AreEqual(11, state.CurrentDay);
            Assert.AreEqual(12, state.NextClosing.Day);
            SectorPair announced = state.NextClosing.Passage;
            Assert.IsTrue(state.Labyrinth.Get(announced.First).HasPassage(announced.Second), "zapowiedziane jeszcze jest otwarte");

            NextEvening(state);
            Assert.IsFalse(state.Labyrinth.Get(announced.First).HasPassage(announced.Second));
            Assert.IsFalse(state.Labyrinth.Get(announced.Second).HasPassage(announced.First));
            Assert.IsNull(state.NextClosing);
            NextEvening(state);
            Assert.IsNull(state.NextClosing);
            NextEvening(state);
            Assert.AreEqual(15, state.NextClosing.Day, "co 3 dni, zapowiedz dzien wczesniej");
        }

        [Test]
        public void WithoutElement_FirstClosesOnDay18()
        {
            GameState state = EveningState(15);
            NextEvening(state);
            Assert.IsNull(state.NextClosing);
            NextEvening(state);
            Assert.AreEqual(18, state.NextClosing.Day);
            NextEvening(state);
            Assert.AreEqual(1, state.ClosedPassages.Count);
            Assert.AreEqual(18, state.ClosedPassages[0].Day);
        }

        [Test]
        public void VisiblePassagesFirst()
        {
            GameState state = EveningState(5);
            foreach (SectorPair passage in PassageClosingRules.Candidates(state))
                Assert.AreEqual(Sector.BaseId, passage.First, "gracz widzi tylko wyjscia z osady");
        }

        // Nic nie zostaje odcięte, a Komora z elementem i Wyjście zostają w zasięgu, nawet gdyby zamykać do skutku.
        [Test]
        public void ClosingUntilNothingLeft_KeepsMapConnectedAndGoalsInReach()
        {
            for (int seed = 1; seed <= 60; seed++)
            {
                GameState state = TestHelpers.MakeState(random: new SeededRandom(seed),
                    labyrinth: LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed)));
                List<SectorPair> candidates = PassageClosingRules.Candidates(state);
                int closed = 0;
                while (candidates.Count > 0)
                {
                    SectorPair passage = candidates[state.Random.NextInt(0, candidates.Count)];
                    state.Labyrinth.Disconnect(passage.First, passage.Second);
                    closed++;
                    candidates = PassageClosingRules.Candidates(state);
                }
                Dictionary<int, int> distances = LabyrinthRules.Distances(state.Labyrinth);
                Assert.Greater(closed, 0, $"seed {seed}");
                Assert.AreEqual(state.Labyrinth.All.Count, distances.Count, $"seed {seed}: cos odciete");
                int reach = ExpeditionRules.MaxReachDistance(state.Config, MissionType.Mapping);
                Assert.LessOrEqual(distances[EscapeRules.Find(state.Labyrinth, SectorLocation.Exit).Id], reach, $"seed {seed}");
                Assert.LessOrEqual(distances[EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber).Id], reach, $"seed {seed}");
            }
        }

        [Test]
        public void PassageOnTeamRoute_WaitsForReturn()
        {
            GameState state = EveningState(5);
            var route = new SectorPair(Sector.BaseId, TestHelpers.Near);
            // Krótki dzień, więc ekipa nocuje; potem zwykły, żeby Komora i Wyjście były w zasięgu.
            int budget = state.Config.MissionTimeBudget;
            state.Config.MissionTimeBudget = 2;
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, TestHelpers.Near, new[] { 0, 1 })).Execute(state);
            state.NextClosing = new PassageClosing(route, 6);
            NextEvening(state);
            Assert.IsNotNull(ExpeditionRules.FindActive(state), "ekipa nocuje");
            Assert.IsTrue(state.Labyrinth.Base.HasPassage(TestHelpers.Near));
            Assert.AreEqual(7, state.NextClosing.Day);
            state.Config.MissionTimeBudget = budget;
            NextEvening(state);
            Assert.IsNull(ExpeditionRules.FindActive(state));
            Assert.IsFalse(state.Labyrinth.Base.HasPassage(TestHelpers.Near));
        }

        [Test]
        public void ClosedAndAnnounced_SurviveSave()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3), content: TestHelpers.NoEventsContent());
            SectorPair closed = PassageClosingRules.Candidates(state)[0];
            state.Labyrinth.Disconnect(closed.First, closed.Second);
            state.ClosedPassages.Add(new PassageClosing(closed, 4));
            state.NextClosing = new PassageClosing(PassageClosingRules.Candidates(state)[0], 7);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.AreEqual((state.NextClosing.Passage, 7), (loaded.NextClosing.Passage, loaded.NextClosing.Day));
            Assert.AreEqual((closed, 4), (loaded.ClosedPassages[0].Passage, loaded.ClosedPassages[0].Day));
            foreach (Sector sector in state.Labyrinth.All)
            {
                Sector other = loaded.Labyrinth.Get(sector.Id);
                CollectionAssert.AreEqual(sector.Passages, other.Passages, sector.Label);
                Assert.AreEqual((sector.Label, sector.Shape.InnerRing, sector.Shape.OuterRing, sector.Shape.StartAngle, sector.Shape.Sweep, sector.IsLarge),
                    (other.Label, other.Shape.InnerRing, other.Shape.OuterRing, other.Shape.StartAngle, other.Shape.Sweep, other.IsLarge));
            }
        }
    }
}
