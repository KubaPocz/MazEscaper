using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Wskazówki i punkty orientacyjne (prototyp 2.0, Etap 5). Labirynt otwarty 5x5: baza C3, Komora E1, Wyjście A5.
    public class ClueTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);
        private static readonly GridPosition ChamberAt = new GridPosition(4, 0);
        private static readonly GridPosition ExitAt = new GridPosition(0, 4);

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
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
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
                        Assert.Greater(ClueRules.GridDistance(other.Position, sector.Position), 1, $"seed {seed}: obok siebie");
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
                    Assert.IsTrue(ClueRules.Fits(state.Labyrinth.Size, clue, goal.Position), $"seed {seed}: falszywa wskazowka");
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

        [TestCase(ClueKind.Distance, 4, "4 pola od bazy")]
        [TestCase(ClueKind.NorthSouth, -1, "na polnoc od bazy")]
        [TestCase(ClueKind.EastWest, 1, "na wschod od bazy")]
        [TestCase(ClueKind.Border, 1, "przy brzegu mapy")]
        public void Measure_AndText_FromBaseToChamber(ClueKind kind, int value, string text)
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            Assert.AreEqual(value, ClueRules.Measure(labyrinth.Size, kind, labyrinth.BasePosition, ChamberAt));
            var clue = new Clue(1, SectorLocation.MechanismChamber, kind, labyrinth.BasePosition, value, false);
            Assert.AreEqual(text, ClueWords.Text(labyrinth, clue));
        }

        [Test]
        public void Text_NamesLandmarkAndItsSector()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            labyrinth.Get(North).Landmark = Landmark.Statue;
            Assert.AreEqual("1 pole od Posagu (C2)",
                ClueWords.Text(labyrinth, new Clue(1, SectorLocation.Exit, ClueKind.Distance, North, 1, true)));
            Assert.AreEqual("w tej samej kolumnie co Posag (C2)",
                ClueWords.Text(labyrinth, new Clue(1, SectorLocation.Exit, ClueKind.EastWest, North, 0, true)));
        }

        [Test]
        public void Candidates_FitAllClues_WithoutKnownSectors()
        {
            GameState state = SearchState();
            GridPosition home = state.Labyrinth.BasePosition;
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Distance, home, 4, false));
            Assert.AreEqual(4, ClueRules.Candidates(state, SectorLocation.MechanismChamber).Count, "cztery rogi");
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.NorthSouth, home, -1, false));
            Assert.AreEqual(2, ClueRules.Candidates(state, SectorLocation.MechanismChamber).Count);
            state.Labyrinth.Get(new GridPosition(0, 0)).State = SectorState.Mapped;
            List<Sector> left = ClueRules.Candidates(state, SectorLocation.MechanismChamber);
            Assert.AreEqual(1, left.Count, "zmapowany rog odpada");
            Assert.AreEqual(ChamberAt, left[0].Position);
            Assert.Greater(ClueRules.Candidates(state, SectorLocation.Exit).Count, 1, "wskazowki o Komorze nie mowia o Wyjsciu");
        }

        [Test]
        public void MappingLandmark_GivesClueMeasuredFromIt()
        {
            GameState state = SearchState();
            state.Labyrinth.Get(North).Landmark = Landmark.Spring;
            Expedition expedition = SendMapping(state);
            Assert.AreEqual(0, state.Clues.Count, "dopiero po powrocie z mapa");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.Result.Mapped);
            Assert.AreEqual(1, state.Clues.Count);
            Assert.AreEqual(North, state.Clues[0].Reference);
            Assert.IsTrue(state.Clues[0].FromLandmark);
            Assert.AreEqual(SectorLocation.MechanismChamber, state.Clues[0].Goal, "najpierw Komora");
        }

        [Test]
        public void TurnedBackTeam_GetsNoLandmarkClue()
        {
            GameState state = SearchState();
            state.Labyrinth.Get(North).Landmark = Landmark.Spring;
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
            Assert.AreEqual(ChamberAt, ClueRules.SearchedGoals(state)[0].Position);
            state.Labyrinth.Get(ChamberAt).State = SectorState.Mapped;
            Assert.AreEqual(ExitAt, ClueRules.SearchedGoals(state)[0].Position);
            Assert.AreEqual(SectorLocation.Exit, ClueSystem.FromTrail(state).Goal, "Komora znana: wskazowki o Wyjsciu");
            state.Labyrinth.Get(ExitAt).State = SectorState.Mapped;
            Assert.AreEqual(0, ClueRules.SearchedGoals(state).Count);
            Assert.IsNull(ClueSystem.FromTrail(state));
        }

        [Test]
        public void CluesAndLandmarks_SurviveSaveAndLoad()
        {
            GameState state = SearchState(random: new SeededRandom(5));
            state.Labyrinth.Get(North).Landmark = Landmark.Camp;
            state.Clues.Add(new Clue(3, SectorLocation.Exit, ClueKind.EastWest, North, -1, true));

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.AreEqual(Landmark.Camp, loaded.Labyrinth.Get(North).Landmark);
            Clue clue = loaded.Clues[0];
            Assert.AreEqual((3, SectorLocation.Exit, ClueKind.EastWest, North, -1, true),
                (clue.Day, clue.Goal, clue.Kind, clue.Reference, clue.Value, clue.FromLandmark));
        }
    }
}
