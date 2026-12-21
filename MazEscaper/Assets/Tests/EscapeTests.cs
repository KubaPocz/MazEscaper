using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Zamknięcie pętli (GDD 1.6, 6.4, 8.1). Labirynt otwarty: baza C3, C2 na północ, C1 na brzegu (dwa na północ).
    public class EscapeTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);
        private static readonly GridPosition TwoNorth = new GridPosition(2, 0);

        private static GameState EveningState(GameContent content = null)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: content ?? TestHelpers.NoEventsContent(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            state.Labyrinth.Get(North).State = SectorState.Mapped;
            Sector exit = state.Labyrinth.Get(TwoNorth);
            exit.Location = SectorLocation.Exit;
            exit.LootRemaining = 0;
            return state;
        }

        private static void NextDay(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        // Treść tylko ze zdarzeniami systemowymi (rana, noc, Komora mechanizmu).
        private static GameState ChamberState(bool hasElement = true, bool mapped = false)
        {
            GameState state = EveningState(TestHelpers.WoundContent("none"));
            Sector chamber = state.Labyrinth.Get(North);
            chamber.State = mapped ? SectorState.Mapped : SectorState.Unknown;
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = hasElement;
            return state;
        }

        // Fazy aż do powrotu wyprawy; decyzje inne niż Komora: pierwsza opcja.
        private static void RunUntilFinished(GameState state, Expedition expedition)
        {
            for (int step = 0; step < 12 && !expedition.IsFinished; step++)
            {
                Expedition waiting;
                while ((waiting = ExpeditionEventRules.PendingDecision(state)) != null)
                    new ResolveExpeditionEventCommand(waiting.Id, waiting.PendingEvent.Definition.Options[0].Id).Execute(state);
                PhaseSystem.NextPhase(state);
            }
            Assert.IsTrue(expedition.IsFinished, "wyprawa wrocila");
        }

        private static void Choose(GameState state, Expedition expedition, string optionId)
        {
            Assert.AreEqual(ExpeditionEventKind.MechanismChamber, expedition.PendingEvent.Definition.Kind, "decyzja w Komorze");
            new ResolveExpeditionEventCommand(expedition.Id, optionId).Execute(state);
        }

        private static Expedition Send(GameState state, MissionType mission, GridPosition target)
        {
            var command = new PlanExpeditionCommand(new ExpeditionPlan(mission, target, new[] { 0, 1 }));
            command.Execute(state);
            return command.Expedition;
        }

        [Test]
        public void Generator_OneChamberFarAway_OneExitOnBorder()
        {
            var config = TestHelpers.MakeState().Config;
            for (int seed = 1; seed <= 100; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                var chambers = new List<Sector>();
                var exits = new List<Sector>();
                foreach (Sector sector in labyrinth.All)
                {
                    if (sector.Location == SectorLocation.MechanismChamber)
                        chambers.Add(sector);
                    if (sector.Location == SectorLocation.Exit)
                        exits.Add(sector);
                }

                Assert.AreEqual(1, chambers.Count, $"seed {seed}");
                Assert.AreEqual(1, exits.Count, $"seed {seed}");
                Assert.IsTrue(chambers[0].HasEscapeElement);
                Assert.IsFalse(chambers[0].IsBase);
                GridPosition exit = exits[0].Position;
                int last = labyrinth.Size - 1;
                Assert.IsTrue(exit.X == 0 || exit.Y == 0 || exit.X == last || exit.Y == last, $"seed {seed}: wyjscie na brzegu");
                Assert.AreEqual(0, exits[0].LootRemaining);
                Assert.LessOrEqual(Distance(labyrinth, chambers[0].Position), ExpeditionRules.MaxReachDistance(config, MissionType.Gathering),
                    $"seed {seed}: Komora w zasiegu wyprawy");
                Assert.LessOrEqual(Distance(labyrinth, exit), ExpeditionRules.MaxReachDistance(config, MissionType.Escape),
                    $"seed {seed}: Wyjscie w zasiegu wyprawy");
                Assert.LessOrEqual(Distance(labyrinth, exit), config.ExitDistanceMax, $"seed {seed}: Wyjscie nie dalej niz zakres");
            }
        }

        // Odległość po prawdziwych przejściach (BFS od bazy).
        private static int Distance(Labyrinth labyrinth, GridPosition target)
        {
            var distances = new Dictionary<GridPosition, int> { [labyrinth.BasePosition] = 0 };
            var queue = new Queue<GridPosition>();
            queue.Enqueue(labyrinth.BasePosition);
            while (queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (Direction direction in labyrinth.Get(current).Passages)
                {
                    GridPosition next = current.Step(direction);
                    if (labyrinth.Contains(next) && !distances.ContainsKey(next))
                    {
                        distances[next] = distances[current] + 1;
                        queue.Enqueue(next);
                    }
                }
            }
            return distances[target];
        }

        [Test]
        public void ChamberMapping_TakeElement_ElementOnReturn_OpensExit()
        {
            GameState state = ChamberState();
            Sector chamber = state.Labyrinth.Get(North);
            Assert.IsFalse(EscapeRules.IsExitOpen(state));

            Expedition expedition = Send(state, MissionType.Mapping, North);
            PhaseSystem.NextPhase(state);
            int timeBefore = expedition.TimeSpent;
            Choose(state, expedition, "take");
            Assert.AreEqual(timeBefore + 2, expedition.TimeSpent, "wyjecie elementu kosztuje czas");
            Assert.AreEqual(0, state.EscapeElementsFound, "element trafia do osady dopiero po powrocie");
            RunUntilFinished(state, expedition);

            Assert.IsTrue(expedition.Result.FoundEscapeElement);
            Assert.AreEqual(SectorState.Mapped, chamber.State, "misja mapowania nadal mapuje");
            Assert.IsFalse(chamber.HasEscapeElement);
            Assert.AreEqual(1, state.EscapeElementsFound);
            Assert.IsTrue(EscapeRules.IsExitOpen(state));
            Assert.IsTrue(EscapeRules.IsLocationVisible(state, state.Labyrinth.Get(TwoNorth)), "otwarte Wyjscie widac na mapie");
        }

        [Test]
        public void ChamberGathering_Later_NoElement_AndNextTeamIsAskedAgain()
        {
            GameState state = ChamberState(mapped: true);
            Expedition first = Send(state, MissionType.Gathering, North);
            PhaseSystem.NextPhase(state);
            Choose(state, first, "later");
            RunUntilFinished(state, first);

            Assert.IsFalse(first.Result.FoundEscapeElement, "samo zbieranie nie zabiera elementu");
            Assert.AreEqual(0, state.EscapeElementsFound);
            Assert.IsTrue(state.Labyrinth.Get(North).HasEscapeElement);

            while (state.Phase != Phase.Evening)
                PhaseSystem.NextPhase(state);
            Expedition second = Send(state, MissionType.Gathering, North);
            PhaseSystem.NextPhase(state);
            Choose(state, second, "take");
            RunUntilFinished(state, second);
            Assert.AreEqual(1, state.EscapeElementsFound);
        }

        [Test]
        public void Chamber_NoDecisionWithoutElement()
        {
            GameState state = ChamberState(hasElement: false);
            Expedition expedition = Send(state, MissionType.Mapping, North);
            PhaseSystem.NextPhase(state);
            Assert.IsNull(expedition.PendingEvent);
        }

        [Test]
        public void Chamber_TurnedBackTeamStillBringsTakenElement()
        {
            GameState state = ChamberState();
            Expedition expedition = Send(state, MissionType.Mapping, North);
            PhaseSystem.NextPhase(state);
            Choose(state, expedition, "take");
            expedition.TurnedBack = true;
            RunUntilFinished(state, expedition);
            Assert.AreEqual(1, state.EscapeElementsFound, "element jest juz w plecaku");
        }

        [Test]
        public void Chamber_CarriedElementSurvivesSaveAndLoad()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5), content: TestHelpers.WoundContent("none"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Expedition expedition = Send(state, MissionType.Mapping, North);
            expedition.CarriesElement = true;

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            Assert.IsTrue(loaded.Expeditions[0].CarriesElement);
        }

        [Test]
        public void Generator_EverySectorClose_ExitOnOtherSideThanChamber()
        {
            var config = TestHelpers.MakeState().Config;
            for (int seed = 1; seed <= 1000; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                Sector chamber = null;
                Sector exit = null;
                foreach (Sector sector in labyrinth.All)
                {
                    Assert.LessOrEqual(Distance(labyrinth, sector.Position), config.MaxSectorDistance,
                        $"seed {seed}: sektor {sector.Label} za daleko od bazy");
                    if (sector.Location == SectorLocation.MechanismChamber)
                        chamber = sector;
                    if (sector.Location == SectorLocation.Exit)
                        exit = sector;
                }
                Assert.IsTrue(LabyrinthGenerator.OnDifferentSides(labyrinth.BasePosition, chamber.Position, exit.Position),
                    $"seed {seed}: Wyjscie po innej stronie bazy niz Komora");
            }
        }

        [Test]
        public void Generator_SameSeed_SameLabyrinth()
        {
            var config = TestHelpers.MakeState().Config;
            Labyrinth a = LabyrinthGenerator.Generate(config, new SeededRandom(42));
            Labyrinth b = LabyrinthGenerator.Generate(config, new SeededRandom(42));
            foreach (Sector sector in a.All)
            {
                Sector other = b.Get(sector.Position);
                CollectionAssert.AreEquivalent(sector.Passages, other.Passages, sector.Label);
                Assert.AreEqual(sector.Location, other.Location, sector.Label);
            }
        }

        [Test]
        public void Escape_OnlyToOpenExit()
        {
            GameState state = EveningState();

            Assert.AreEqual(ExpeditionBlockReason.ExitClosed,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, TwoNorth, new[] { 0, 1 })).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.NotAnExit,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, North, new[] { 0, 1 })).BlockReason);
            Assert.AreEqual(MissionType.Mapping, ExpeditionRules.DefaultMission(state, state.Labyrinth.Get(TwoNorth)));

            state.EscapeElementsFound = 1;

            Assert.AreEqual(ExpeditionBlockReason.None,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, TwoNorth, new[] { 0, 1 })).BlockReason);
            Assert.AreEqual(MissionType.Escape, ExpeditionRules.DefaultMission(state, state.Labyrinth.Get(TwoNorth)));
        }

        [Test]
        public void Escape_ReachingExitWins_EvenOnLastDay()
        {
            GameState state = EveningState();
            state.EscapeElementsFound = 1;
            state.ClosingDaysLeft = 1;
            Expedition expedition = Send(state, MissionType.Escape, TwoNorth);

            NextDay(state);

            Assert.IsTrue(expedition.Result.Escaped);
            Assert.AreEqual(GameOutcome.Escaped, state.Outcome);
            Assert.AreEqual(1, state.ClosingDaysLeft, "po ucieczce licznik juz nie liczy");
            Assert.AreEqual(PhaseBlockReason.GameOver, PhaseRules.BlockReason(state));
            Assert.AreEqual(ExpeditionBlockReason.GameOver,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Gathering, North, new[] { 2, 3 })).BlockReason);
        }

        [Test]
        public void ClosingCounter_CountsDownEachEvening_ZeroLoses()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.NoEventsContent());
            Assert.AreEqual(25, state.ClosingDaysLeft);
            state.ClosingDaysLeft = 2;

            NextDay(state); // ranek -> dzień -> wieczór dnia 1
            Assert.AreEqual(1, state.ClosingDaysLeft);
            Assert.IsFalse(state.IsOver);

            NextDay(state); // ranek dnia 2 -> wieczór dnia 2
            Assert.AreEqual(0, state.ClosingDaysLeft);
            Assert.AreEqual(GameOutcome.LabyrinthClosed, state.Outcome);
            Assert.Throws<System.InvalidOperationException>(() => new AdvancePhaseCommand().Execute(state));
        }

        [Test]
        public void AllDead_Loses()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.NoEventsContent());
            foreach (Resident resident in state.Residents.ToArray())
                MortalitySystem.Kill(state, resident, "test");

            NextDay(state);

            Assert.AreEqual(GameOutcome.AllDead, state.Outcome);
            Assert.AreEqual(25, state.ClosingDaysLeft, "koniec gry przed odliczeniem dnia");
        }
    }
}
