using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Zamknięcie pętli (GDD 1.6, 6.4, 8.1). Labirynt otwarty: Near przy osadzie, Beyond za nim (dwa przejścia).
    public class EscapeTests
    {
        private const int Near = TestHelpers.Near;
        private const int Beyond = TestHelpers.Beyond;

        private static GameState EveningState(GameContent content = null)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: content ?? TestHelpers.NoEventsContent(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            Sector exit = state.Labyrinth.Get(Beyond);
            exit.Location = SectorLocation.Exit;
            exit.LootRemaining = 0;
            exit.State = SectorState.Mapped;
            return state;
        }

        private static void NextDay(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        // Treść tylko ze zdarzeniami systemowymi (rana, noc, Komora mechanizmu).
        private static GameState ChamberState(bool hasElement = true, bool mapped = false)
        {
            GameState state = EveningState(TestHelpers.WoundContent("none"));
            Sector chamber = state.Labyrinth.Get(Near);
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
                    TestHelpers.ChooseFirstPossible(state, waiting);
                PhaseSystem.NextPhase(state);
            }
            Assert.IsTrue(expedition.IsFinished, "wyprawa wróciła");
        }

        private static void Choose(GameState state, Expedition expedition, string optionId)
        {
            Assert.AreEqual(ExpeditionEventKind.MechanismChamber, expedition.PendingEvent.Definition.Kind, "decyzja w Komorze");
            new ResolveExpeditionEventCommand(expedition.Id, optionId).Execute(state);
        }

        private static ExpeditionPlan EscapePlan(GameState state)
        {
            return new ExpeditionPlan(MissionType.Escape, Beyond, EscapeRules.Crew(state));
        }

        private static Expedition Send(GameState state, MissionType mission, int target)
        {
            var command = new PlanExpeditionCommand(mission == MissionType.Escape
                ? EscapePlan(state)
                : new ExpeditionPlan(mission, target, new[] { 0, 1 }));
            command.Execute(state);
            return command.Expedition;
        }

        // Wyjście niezmapowane, a do wskazówki pasuje tylko jego strefa albo jeszcze jedna (3B).
        private static GameState DeducedExit(bool certain = true)
        {
            GameState state = EveningState();
            state.Labyrinth.Get(Beyond).Location = SectorLocation.None;
            state.Labyrinth.Get(Beyond).State = SectorState.Mapped;
            state.Labyrinth.Get(TestHelpers.Outer).Location = SectorLocation.Exit;
            state.Clues.Add(new Clue(1, SectorLocation.Exit, ClueKind.Distance, Beyond, 1, true));
            if (certain)
                state.Labyrinth.Get(14).State = SectorState.Mapped;
            state.EscapeElementsFound = state.Config.EscapeElementsRequired;
            return state;
        }

        private static ExpeditionBlockReason EscapeBlock(GameState state, int target)
        {
            return ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, target, EscapeRules.Crew(state))).BlockReason;
        }

        [Test]
        public void OnlyFittingSector_EscapeWithoutMapping_Wins()
        {
            GameState state = DeducedExit();
            Sector exit = state.Labyrinth.Get(TestHelpers.Outer);
            Assert.AreEqual(exit, EscapeRules.LocatedExit(state));
            Assert.AreEqual(MissionType.Escape, ExpeditionRules.DefaultMission(state, exit));
            Assert.AreEqual(ExpeditionBlockReason.None, EscapeBlock(state, exit.Id));

            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Escape, exit.Id, EscapeRules.Crew(state)));
            command.Execute(state);
            RunUntilFinished(state, command.Expedition);
            Assert.AreEqual(GameOutcome.Escaped, state.Outcome);
        }

        [Test]
        public void TwoFittingSectors_ExitNotCertain_NoEscapeAndNoHint()
        {
            GameState state = DeducedExit(certain: false);
            Assert.AreEqual(2, ClueRules.Candidates(state, SectorLocation.Exit).Count);
            Assert.IsFalse(EscapeRules.CanPlanEscape(state));
            foreach (Sector sector in ClueRules.Candidates(state, SectorLocation.Exit))
            {
                Assert.AreEqual(MissionType.Mapping, ExpeditionRules.DefaultMission(state, sector), "obie strefy wyglądają tak samo");
                Assert.AreEqual(ExpeditionBlockReason.NotAnExit, EscapeBlock(state, sector.Id));
            }
            Assert.AreEqual("", UiClueText.EscapeNote(state));
        }

        [Test]
        public void OnlyFittingSector_ClosedExit_StillNeedsElement()
        {
            GameState state = DeducedExit();
            state.EscapeElementsFound = 0;
            Assert.IsFalse(EscapeRules.CanPlanEscape(state));
            Assert.AreEqual(ExpeditionBlockReason.ExitClosed, EscapeBlock(state, TestHelpers.Outer));
            StringAssert.Contains("wystarczy element", UiClueText.EscapeNote(state));
        }

        [Test]
        public void OnlyFittingSector_WithoutKnownWay_MustFindRoute()
        {
            GameState state = DeducedExit();
            state.Labyrinth.Get(Beyond).State = SectorState.Unknown;
            Assert.IsNotNull(EscapeRules.LocatedExit(state));
            Assert.AreEqual(ExpeditionBlockReason.TargetUnreachable, EscapeBlock(state, TestHelpers.Outer));
        }

        [Test]
        public void Generator_OneChamberFarAway_OneExitInLastRing()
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
                int exit = exits[0].Id;
                Assert.AreEqual(RingGeometry.RingCount, exits[0].Shape.OuterRing, $"seed {seed}: wyjście w ostatnim kręgu");
                Assert.AreEqual(0, exits[0].LootRemaining);
                Assert.LessOrEqual(Distance(labyrinth, chambers[0].Id), ExpeditionRules.MaxReachDistance(config, MissionType.Gathering),
                    $"seed {seed}: Komora w zasięgu wyprawy");
                Assert.LessOrEqual(Distance(labyrinth, exit), ExpeditionRules.MaxReachDistance(config, MissionType.Mapping),
                    $"seed {seed}: Wyjście w zasięgu wyprawy");
                Assert.LessOrEqual(Distance(labyrinth, exit), config.ExitDistanceMax, $"seed {seed}: Wyjście nie dalej niż zakres");
            }
        }

        private static int Distance(Labyrinth labyrinth, int target)
        {
            return LabyrinthRules.Distances(labyrinth)[target];
        }

        [Test]
        public void ChamberMapping_TakeElement_ElementOnReturn_OpensExit()
        {
            GameState state = ChamberState();
            Sector chamber = state.Labyrinth.Get(Near);
            Assert.IsFalse(EscapeRules.IsExitOpen(state));

            Expedition expedition = Send(state, MissionType.Mapping, Near);
            PhaseSystem.NextPhase(state);
            int timeBefore = expedition.TimeSpent;
            Choose(state, expedition, "take");
            Assert.AreEqual(timeBefore + 4, expedition.TimeSpent, "wyjęcie elementu kosztuje czas");
            Assert.AreEqual(0, state.EscapeElementsFound, "element trafia do osady dopiero po powrocie");
            RunUntilFinished(state, expedition);

            Assert.IsTrue(expedition.Result.FoundEscapeElement);
            Assert.AreEqual(SectorState.Mapped, chamber.State, "misja mapowania nadal mapuje");
            Assert.IsFalse(chamber.HasEscapeElement);
            Assert.AreEqual(1, state.EscapeElementsFound);
            Assert.IsTrue(EscapeRules.IsExitOpen(state));
            Assert.IsTrue(EscapeRules.CanPlanEscape(state), "Wyjście zmapowane i otwarte");
        }

        [Test]
        public void ChamberGathering_Later_NoElement_AndNextTeamIsAskedAgain()
        {
            GameState state = ChamberState(mapped: true);
            Expedition first = Send(state, MissionType.Gathering, Near);
            PhaseSystem.NextPhase(state);
            Choose(state, first, "later");
            RunUntilFinished(state, first);

            Assert.IsFalse(first.Result.FoundEscapeElement, "samo zbieranie nie zabiera elementu");
            Assert.AreEqual(0, state.EscapeElementsFound);
            Assert.IsTrue(state.Labyrinth.Get(Near).HasEscapeElement);

            while (state.Phase != Phase.Evening)
                PhaseSystem.NextPhase(state);
            Expedition second = Send(state, MissionType.Gathering, Near);
            PhaseSystem.NextPhase(state);
            Choose(state, second, "take");
            RunUntilFinished(state, second);
            Assert.AreEqual(1, state.EscapeElementsFound);
        }

        // Bez tego odłożenie elementu na później przy pustej Komorze blokowało wygraną na resztę gry.
        [Test]
        public void ChamberWithoutLoot_CanStillBeVisitedForTheElement()
        {
            GameState state = ChamberState(mapped: true);
            state.Labyrinth.Get(Near).LootRemaining = 0;
            Expedition expedition = Send(state, MissionType.Gathering, Near);
            PhaseSystem.NextPhase(state);
            Choose(state, expedition, "take");
            RunUntilFinished(state, expedition);
            Assert.AreEqual(1, state.EscapeElementsFound);

            Assert.AreEqual(ExpeditionBlockReason.NoLootLeft, ExpeditionRules.Estimate(state,
                new ExpeditionPlan(MissionType.Gathering, Near, new[] { 0, 1 })).BlockReason, "element już zabrany");
        }

        [Test]
        public void Chamber_NoDecisionWithoutElement()
        {
            GameState state = ChamberState(hasElement: false);
            Expedition expedition = Send(state, MissionType.Mapping, Near);
            PhaseSystem.NextPhase(state);
            Assert.IsNull(expedition.PendingEvent);
        }

        [Test]
        public void Chamber_TurnedBackTeamStillBringsTakenElement()
        {
            GameState state = ChamberState();
            Expedition expedition = Send(state, MissionType.Mapping, Near);
            PhaseSystem.NextPhase(state);
            Choose(state, expedition, "take");
            expedition.TurnedBack = true;
            RunUntilFinished(state, expedition);
            Assert.AreEqual(1, state.EscapeElementsFound, "element jest już w plecaku");
        }

        [Test]
        public void Chamber_CarriedElementSurvivesSaveAndLoad()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5), content: TestHelpers.WoundContent("none"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Expedition expedition = Send(state, MissionType.Mapping, Near);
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
                    Assert.LessOrEqual(Distance(labyrinth, sector.Id), config.MaxSectorDistance,
                        $"seed {seed}: sektor {sector.Label} za daleko od bazy");
                    if (sector.Location == SectorLocation.MechanismChamber)
                        chamber = sector;
                    if (sector.Location == SectorLocation.Exit)
                        exit = sector;
                }
                Assert.IsTrue(LabyrinthGenerator.OnDifferentSides(chamber, exit),
                    $"seed {seed}: Wyjście po innej stronie bazy niż Komora");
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
                Sector other = b.Get(sector.Id);
                CollectionAssert.AreEquivalent(sector.Passages, other.Passages, sector.Label);
                Assert.AreEqual(sector.Location, other.Location, sector.Label);
                Assert.AreEqual(sector.Landmark, other.Landmark, sector.Label);
            }
        }

        [Test]
        public void Escape_OnlyToOpenExit()
        {
            GameState state = EveningState();

            Assert.AreEqual(ExpeditionBlockReason.ExitClosed,
                ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.NotAnExit,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, Near, new[] { 0, 1 })).BlockReason);
            Assert.AreNotEqual(MissionType.Escape, ExpeditionRules.DefaultMission(state, state.Labyrinth.Get(Beyond)));

            state.EscapeElementsFound = 1;

            Assert.AreEqual(ExpeditionBlockReason.None,
                ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason);
            Assert.AreEqual(MissionType.Escape, ExpeditionRules.DefaultMission(state, state.Labyrinth.Get(Beyond)));
        }

        // Etap 5: otwarcie Wyjścia nie zdradza jego miejsca.
        [Test]
        public void Escape_OpenButUnknownExit_IsHiddenAndBlocked()
        {
            GameState state = EveningState();
            state.EscapeElementsFound = 1;
            Sector exit = state.Labyrinth.Get(Beyond);
            exit.State = SectorState.Unknown;

            Assert.IsFalse(EscapeRules.IsLocationVisible(exit));
            Assert.IsFalse(EscapeRules.CanPlanEscape(state));
            Assert.AreEqual(MissionType.Mapping, ExpeditionRules.DefaultMission(state, exit));
            Assert.AreEqual(ExpeditionBlockReason.NotAnExit, ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason);
        }

        [Test]
        public void Escape_NeedsWholeSettlement()
        {
            GameState state = EveningState();
            state.EscapeElementsFound = 1;
            Assert.AreEqual(ExpeditionBlockReason.SettlementIncomplete,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Escape, Beyond, new[] { 0, 1, 2, 3 })).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.None, ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason,
                "limit ekipy nie dotyczy ucieczki");

            MortalitySystem.Kill(state, state.Residents[0], "test");
            Assert.AreEqual(ExpeditionBlockReason.None, ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason,
                "cała osada to żyjący");
        }

        [Test]
        public void Escape_WaitsForThoseWhoCannotGo()
        {
            GameState state = EveningState(TestHelpers.WoundContent("none"));
            state.EscapeElementsFound = 1;
            Assert.IsEmpty(EscapeRules.NotReady(state));

            Resident afraid = state.Residents[4];
            afraid.Stress = state.Config.StressFearMin;
            Assert.AreEqual(ExpeditionBlockReason.SettlementNotReady, ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason);
            CollectionAssert.AreEqual(new[] { afraid }, EscapeRules.NotReady(state));

            afraid.Stress = 0;
            Assert.IsTrue(ExpeditionRules.Estimate(state, EscapePlan(state)).CanSend);
            afraid.Statuses.Add(new ResidentStatus(state.Content.FindStatus(StatusIds.Wounded), null, null));
            Assert.AreEqual(ExpeditionBlockReason.SettlementNotReady, ExpeditionRules.Estimate(state, EscapePlan(state)).BlockReason);
        }

        [Test]
        public void Escape_OneWayTime_SuppliesAndDiceForEveryone()
        {
            GameState state = EveningState();
            state.EscapeElementsFound = 1;
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, EscapePlan(state));

            Assert.AreEqual(2, estimate.TravelTime);
            Assert.AreEqual(0, estimate.ReturnTime);
            Assert.AreEqual(2, estimate.TotalTime, "bez powrotu");
            Assert.AreEqual(5 * state.Config.ExpeditionFoodPerPersonPerDay * estimate.SupplyDays, estimate.Food);
            Assert.AreEqual(5 * state.Config.ExpeditionWaterPerPersonPerDay * estimate.SupplyDays, estimate.Water);

            Assert.AreEqual(15, estimate.CrewDice, "po trzy kości od każdego");
        }

        [Test]
        public void Escape_HasItsOwnEvents_WithoutFindsForTheSettlement()
        {
            GameContent content = GameContent.CreatePrototype();
            var escape = ExpeditionEventRules.Candidates(content, MissionType.Escape).ConvertAll(e => e.Id);
            var mapping = ExpeditionEventRules.Candidates(content, MissionType.Mapping).ConvertAll(e => e.Id);
            CollectionAssert.IsSubsetOf(new[] { "walls", "weary", "trap" }, escape);
            foreach (string find in new[] { "woodpile", "spring", "stash", "medkit", "trail" })
            {
                CollectionAssert.DoesNotContain(escape, find);
                CollectionAssert.Contains(mapping, find);
            }
            CollectionAssert.DoesNotContain(mapping, "walls");

            // Wszystko, z czego nie da się zawrócić ani czego nie da się ominąć, ma opcję zawsze dostępną.
            foreach (ExpeditionEventDefinition definition in ExpeditionEventRules.Candidates(content, MissionType.Escape))
                Assert.IsTrue(System.Linq.Enumerable.Any(definition.Options, o => o.IsFree), definition.Id);
        }

        [Test]
        public void Escape_EventCountIsFixed()
        {
            GameState state = EveningState(TestHelpers.WoundContent("walls", "weary", "trap"));
            state.Config.EscapeSurprises = 2;
            state.Labyrinth.Get(Beyond).HazardIds.Add("trap");
            state.EscapeElementsFound = 1;
            Expedition expedition = Send(state, MissionType.Escape, Beyond);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(3, expedition.Events.Count, "dwie niespodzianki ucieczki i zapowiedziana pułapka");
        }

        // Kulminacja ucieczki: po wszystkich zdarzeniach brama, dopiero przy niej cała osada rzuca kośćmi.
        [Test]
        public void Escape_EndsWithGate_WholeSettlementRolls()
        {
            GameState state = EveningState(TestHelpers.WoundContent("walls", "weary"));
            state.Config.EscapeSurprises = 2;
            state.EscapeElementsFound = 1;
            Expedition expedition = Send(state, MissionType.Escape, Beyond);
            PhaseSystem.NextPhase(state);
            while (expedition.PendingEvent.Definition.Kind == ExpeditionEventKind.Random)
            {
                Assert.AreEqual(0, expedition.Dice.Dice.Count);
                string free = System.Linq.Enumerable.First(expedition.PendingEvent.Definition.Options, o => o.IsFree).Id;
                new ResolveExpeditionEventCommand(expedition.Id, free).Execute(state);
            }

            Assert.AreEqual(ExpeditionEventKind.FinalGate, expedition.PendingEvent.Definition.Kind);
            Assert.AreEqual(15, expedition.Dice.Dice.Count);
            TestHelpers.SetPool(expedition, 6, 6, 1);
            new ResolveExpeditionEventCommand(expedition.Id, "lever", new[] { 0, 1 }).Execute(state);
            Assert.IsNull(expedition.PendingEvent, "brama tylko raz");
        }

        [Test]
        public void Escape_ReachingExitWins_EvenOnLastDay()
        {
            GameState state = EveningState();
            state.EscapeElementsFound = 1;
            state.ClosingDaysLeft = 1;
            Expedition expedition = Send(state, MissionType.Escape, Beyond);

            NextDay(state);

            Assert.IsTrue(expedition.Result.Escaped);
            Assert.AreEqual(GameOutcome.Escaped, state.Outcome);
            Assert.AreEqual(1, state.ClosingDaysLeft, "po ucieczce licznik już nie liczy");
            Assert.AreEqual(PhaseBlockReason.GameOver, PhaseRules.BlockReason(state));
            Assert.AreEqual(ExpeditionBlockReason.GameOver,
                ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Gathering, Near, new[] { 2, 3 })).BlockReason);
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
