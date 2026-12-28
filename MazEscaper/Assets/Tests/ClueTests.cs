using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Wskazówki i punkty orientacyjne (prototyp 2.0, Etap 5). Labirynt otwarty: Komora 3A, Wyjście 3G po drugiej stronie.
    public class ClueTests
    {
        private const int Near = TestHelpers.Near;
        private const int ChamberAt = TestHelpers.Outer;
        private const int ExitAt = 19;

        private static GameState SearchState(GameContent content = null, IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(),
                content: content ?? TestHelpers.WoundContent("none"), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Sector chamber = state.Labyrinth.Get(ChamberAt);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            state.Labyrinth.Get(ExitAt).Location = SectorLocation.Exit;
            return state;
        }

        private static Expedition SendMapping(GameState state)
        {
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        [Test]
        public void Generator_LandmarksAllDifferent_NotInSpecialSectors_NotAdjacent()
        {
            GameConfig config = TestHelpers.MakeState().Config;
            for (int seed = 1; seed <= 500; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                var placed = new List<Sector>();
                var kinds = new HashSet<Landmark>();
                foreach (Sector sector in labyrinth.All)
                {
                    if (sector.Landmark == Landmark.None)
                        continue;
                    Assert.IsTrue(kinds.Add(sector.Landmark), $"seed {seed}: dwa razy {sector.Landmark}");
                    Assert.IsFalse(sector.IsBase, $"seed {seed}");
                    Assert.AreEqual(SectorLocation.None, sector.Location, $"seed {seed}");
                    foreach (Sector other in placed)
                        Assert.Greater(labyrinth.WallDistance(other.Id, sector.Id), 1, $"seed {seed}: obok siebie");
                    placed.Add(sector);
                }
                Assert.AreEqual(config.LandmarkCount, placed.Count, $"seed {seed}");
            }
        }

        [Test]
        public void Generator_FullClueSetPointsToOneSector()
        {
            GameConfig config = TestHelpers.MakeState().Config;
            for (int seed = 1; seed <= 1000; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                Assert.IsTrue(ClueRules.IsComplete(labyrinth, EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber)), $"seed {seed}: Komora");
                Assert.IsTrue(ClueRules.IsComplete(labyrinth, EscapeRules.Find(labyrinth, SectorLocation.Exit)), $"seed {seed}: Wyjscie");
            }
        }

        // Każda wskazówka jest prawdziwa i coś zawęża, a gdy znane są wszystkie punkty, kolejne zostawiają po jednym sektorze.
        [Test]
        public void Clues_AlwaysTrue_AlwaysNarrow_EndWithOneSectorEach()
        {
            GameConfig config = TestHelpers.MakeState().Config;
            for (int seed = 1; seed <= 200; seed++)
            {
                GameState state = TestHelpers.MakeState(random: new SeededRandom(seed),
                    labyrinth: LabyrinthGenerator.Generate(config, new SeededRandom(seed)));
                foreach (Sector sector in state.Labyrinth.All)
                {
                    if (sector.Landmark != Landmark.None)
                        sector.State = SectorState.Mapped;
                }

                while (true)
                {
                    int before = CandidateSum(state);
                    Clue clue = ClueSystem.FromTrail(state);
                    if (clue == null)
                        break;
                    Sector goal = EscapeRules.Find(state.Labyrinth, clue.Goal);
                    Assert.IsTrue(ClueRules.Fits(state.Labyrinth, clue, goal), $"seed {seed}: falszywa wskazowka");
                    Assert.Less(CandidateSum(state), before, $"seed {seed}: wskazowka nic nie dala");
                }

                foreach (SectorLocation location in new[] { SectorLocation.MechanismChamber, SectorLocation.Exit })
                {
                    List<Sector> candidates = ClueRules.Candidates(state, location);
                    Assert.AreEqual(1, candidates.Count, $"seed {seed}: {location}");
                    Assert.AreEqual(location, candidates[0].Location, $"seed {seed}");
                }
            }
        }

        private static int CandidateSum(GameState state)
        {
            return ClueRules.Candidates(state, SectorLocation.MechanismChamber).Count + ClueRules.Candidates(state, SectorLocation.Exit).Count;
        }

        [TestCase(ClueKind.Ring, Sector.BaseId, 3, "w trzecim kregu")]
        [TestCase(ClueKind.Distance, Sector.BaseId, 3, "3 strefy od osady")]
        [TestCase(ClueKind.Distance, TestHelpers.Near, 2, "2 strefy od Posagu (1A)")]
        [TestCase(ClueKind.Side, TestHelpers.Near, -1, "przeciwnie do ruchu zegara od Posagu (1A)")]
        [TestCase(ClueKind.Side, 4, 1, "zgodnie z ruchem zegara od Posagu (1D)")]
        public void Measure_AndText_ToChamber(ClueKind kind, int reference, int value, string text)
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            if (reference != Sector.BaseId)
                labyrinth.Get(reference).Landmark = Landmark.Statue;
            Assert.AreEqual(value, ClueRules.Measure(labyrinth, kind, reference, labyrinth.Get(ChamberAt)));
            Assert.AreEqual(text, ClueWords.Text(labyrinth, new Clue(1, SectorLocation.MechanismChamber, kind, reference, value, false)));
        }

        // Sektor na dwóch kręgach pasuje do wskazówki o każdym z nich.
        [Test]
        public void RingClue_FitsSpanningSectorInBothRings()
        {
            Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(1));
            Sector wide = null;
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.Shape.InnerRing != sector.Shape.OuterRing)
                    wide = sector;
            }
            for (int ring = 1; ring <= RingGeometry.RingCount; ring++)
            {
                Assert.AreEqual(ring >= 2, ClueRules.Fits(labyrinth,
                    new Clue(1, SectorLocation.MechanismChamber, ClueKind.Ring, Sector.BaseId, ring, false), wide));
            }
        }

        [Test]
        public void Candidates_FitAllClues_WithoutKnownSectors()
        {
            GameState state = SearchState();
            Assert.AreEqual(24, ClueRules.Candidates(state, SectorLocation.MechanismChamber).Count, "bez wskazowek kazda strefa");
            Assert.AreEqual(12, ClueRules.Candidates(state, SectorLocation.Exit).Count, "Wyjscie zawsze w ostatnim kregu");
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Ring, Sector.BaseId, 3, false));
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Distance, TestHelpers.Beyond, 1, false));
            Assert.AreEqual(2, ClueRules.Candidates(state, SectorLocation.MechanismChamber).Count, "3A i 3B");
            state.Labyrinth.Get(14).State = SectorState.Mapped;
            List<Sector> left = ClueRules.Candidates(state, SectorLocation.MechanismChamber);
            Assert.AreEqual(1, left.Count, "zmapowana odpada");
            Assert.AreEqual(ChamberAt, left[0].Id);
            Assert.AreEqual(11, ClueRules.Candidates(state, SectorLocation.Exit).Count, "wskazowki o Komorze nie mowia o Wyjsciu");
        }

        [Test]
        public void MappingLandmark_GivesClueMeasuredFromIt()
        {
            GameState state = SearchState();
            state.Labyrinth.Get(Near).Landmark = Landmark.Spring;
            Expedition expedition = SendMapping(state);
            Assert.AreEqual(0, state.Clues.Count, "dopiero po powrocie z mapa");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.Result.Mapped);
            Assert.AreEqual(1, state.Clues.Count);
            Assert.AreEqual(Near, state.Clues[0].Reference);
            Assert.IsTrue(state.Clues[0].FromLandmark);
            Assert.AreEqual(SectorLocation.MechanismChamber, state.Clues[0].Goal, "najpierw Komora");
        }

        [Test]
        public void TurnedBackTeam_GetsNoLandmarkClue()
        {
            GameState state = SearchState();
            state.Labyrinth.Get(Near).Landmark = Landmark.Spring;
            Expedition expedition = SendMapping(state);
            expedition.TurnedBack = true;
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(0, state.Clues.Count);
        }

        [Test]
        public void Trail_GivesClue_AndMapsNothing()
        {
            GameState state = SearchState(TestHelpers.WoundContent("trail"));
            Expedition expedition = SendMapping(state);
            new ResolveExpeditionEventCommand(expedition.Id, "follow").Execute(state);

            Assert.AreEqual(1, state.Clues.Count);
            Assert.IsFalse(state.Clues[0].FromLandmark);
            StringAssert.Contains(ClueWords.Text(state.Labyrinth, state.Clues[0]), expedition.Events[0].Outcome);
            Assert.AreEqual(1, LabyrinthRules.CountInState(state.Labyrinth, SectorState.Mapped)
                + LabyrinthRules.CountInState(state.Labyrinth, SectorState.Explored), "znana tylko baza");
        }

        [Test]
        public void SearchedGoals_ChamberThenExit_KnownOnesDropOut()
        {
            GameState state = SearchState();
            Assert.AreEqual(2, ClueRules.SearchedGoals(state).Count);
            Assert.AreEqual(ChamberAt, ClueRules.SearchedGoals(state)[0].Id);
            state.Labyrinth.Get(ChamberAt).State = SectorState.Mapped;
            Assert.AreEqual(ExitAt, ClueRules.SearchedGoals(state)[0].Id);
            Assert.IsNull(ClueSystem.FromTrail(state), "z osady kazda strefa ostatniego kregu jest tak samo daleko");
            state.Labyrinth.Get(ChamberAt).Landmark = Landmark.Statue;
            Assert.AreEqual(SectorLocation.Exit, ClueSystem.FromTrail(state).Goal, "Komora znana: wskazowki o Wyjsciu");
            state.Labyrinth.Get(ExitAt).State = SectorState.Mapped;
            Assert.AreEqual(0, ClueRules.SearchedGoals(state).Count);
            Assert.IsNull(ClueSystem.FromTrail(state));
        }

        [Test]
        public void CluesAndLandmarks_SurviveSaveAndLoad()
        {
            GameState state = SearchState(random: new SeededRandom(5));
            state.Labyrinth.Get(Near).Landmark = Landmark.Camp;
            state.Clues.Add(new Clue(3, SectorLocation.Exit, ClueKind.Side, Near, -1, true));

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.AreEqual(Landmark.Camp, loaded.Labyrinth.Get(Near).Landmark);
            Clue clue = loaded.Clues[0];
            Assert.AreEqual((3, SectorLocation.Exit, ClueKind.Side, Near, -1, true),
                (clue.Day, clue.Goal, clue.Kind, clue.Reference, clue.Value, clue.FromLandmark));
        }
    }
}
