using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Labirynt otwarty (OpenLabyrinth): baza C3, sąsiad na północ C2 w odległości 1.
    // Treść bez wydarzeń: FakeRandom.ChanceResult steruje tylko wypadkiem na wyprawie.
    public class ExpeditionTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);
        private static readonly GridPosition TwoNorth = new GridPosition(2, 0);

        private static GameState EveningState(FakeRandom random = null, int food = 80, int water = 80, Labyrinth labyrinth = null)
        {
            GameState state = TestHelpers.MakeState(food, water, random: random ?? new FakeRandom(),
                content: TestHelpers.NoEventsContent(), labyrinth: labyrinth ?? TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            return state;
        }

        private static ExpeditionPlan Plan(MissionType mission, GridPosition target, params int[] members)
        {
            return new ExpeditionPlan(mission, target, members);
        }

        private static ExpeditionPlan PlanWithReserve(MissionType mission, GridPosition target, params int[] members)
        {
            return new ExpeditionPlan(mission, target, members, extraSupplyDay: true);
        }

        // Wieczór -> rano -> dzień -> wieczór następnego dnia.
        private static void NextDay(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        private static Expedition Send(GameState state, ExpeditionPlan plan)
        {
            var command = new PlanExpeditionCommand(plan);
            command.Execute(state);
            return command.Expedition;
        }

        // ---------- ocena planu ----------

        [Test]
        public void Estimate_MappingNeighbor_OneDayTimeAndSupplies()
        {
            GameState state = EveningState();

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1));

            Assert.AreEqual(ExpeditionBlockReason.None, estimate.BlockReason);
            Assert.AreEqual(1, estimate.TravelTime);
            Assert.AreEqual(1, estimate.ActionTime);
            Assert.AreEqual(3, estimate.TotalTime);
            Assert.AreEqual(1, estimate.Days);
            Assert.AreEqual(8, estimate.Food);
            Assert.AreEqual(8, estimate.Water);
            Assert.IsNull(estimate.AccidentChance, "zagrozenie nieznanego sektora jest nieznane");
            Assert.AreEqual(2, estimate.DepartureDay);
            Assert.AreEqual(2, estimate.ReturnDay);
        }

        [Test]
        public void Estimate_GatheringKnownSector_RiskAndLootRange()
        {
            GameState state = EveningState(labyrinth: TestHelpers.OpenLabyrinth(threat: ThreatLevel.Medium, lootAmount: 15));
            state.Labyrinth.Get(North).State = SectorState.Mapped;

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, North, 0, 1));

            Assert.AreEqual(ExpeditionBlockReason.None, estimate.BlockReason);
            Assert.AreEqual(4, estimate.TotalTime, "1 + 2 przeszukanie + 1");
            Assert.AreEqual(0.20f, estimate.AccidentChance.Value, 0.0001f);
            Assert.AreEqual(12, estimate.LootMin, "2 osoby x 6");
            Assert.AreEqual(15, estimate.LootMax, "2 x 10 = 20, ale w sektorze zostalo 15");
        }

        // GDD 3.5: ponad budżet = nocleg, dwa dni i zapasy na dwa dni.
        [Test]
        public void Estimate_OverBudget_TwoDaysAndDoubleSupplies()
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 5;

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1));

            Assert.AreEqual(11, estimate.TotalTime);
            Assert.AreEqual(2, estimate.Days);
            Assert.AreEqual(16, estimate.Food);
            Assert.AreEqual(3, estimate.ReturnDay);
            Assert.IsTrue(estimate.CanSend);
        }

        [Test]
        public void Estimate_OverTwoDayBudget_TooFar()
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 10;

            Assert.AreEqual(ExpeditionBlockReason.TooFar,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1)).BlockReason);
        }

        [Test]
        public void Estimate_ExtraSupplyDay_PacksOneMoreDay()
        {
            GameState state = EveningState();

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, PlanWithReserve(MissionType.Mapping, North, 0, 1, 2));

            Assert.AreEqual(1, estimate.Days);
            Assert.AreEqual(2, estimate.SupplyDays);
            Assert.AreEqual(24, estimate.Food, "3 osoby x 4 x 2 dni");
        }

        // ---------- powody blokady ----------

        [Test]
        public void Block_OnlyInEvening()
        {
            GameState state = EveningState();
            state.Phase = Phase.Day;

            Assert.AreEqual(ExpeditionBlockReason.NotEveningPhase,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1)).BlockReason);
        }

        [Test]
        public void Block_TargetChecks()
        {
            GameState state = EveningState();
            Labyrinth labyrinth = state.Labyrinth;

            Assert.AreEqual(ExpeditionBlockReason.TargetIsBase,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, labyrinth.BasePosition, 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.UnknownTarget,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, new GridPosition(7, 7), 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.TargetUnreachable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, TwoNorth, 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.NotMappedYet,
                ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, North, 0, 1)).BlockReason);

            labyrinth.Get(North).State = SectorState.Mapped;
            Assert.AreEqual(ExpeditionBlockReason.AlreadyMapped,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1)).BlockReason);

            labyrinth.Get(North).LootRemaining = 0;
            Assert.AreEqual(ExpeditionBlockReason.NoLootLeft,
                ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, North, 0, 1)).BlockReason);
        }

        [Test]
        public void Block_CrewSizeAndAvailability()
        {
            GameState state = EveningState();

            Assert.AreEqual(ExpeditionBlockReason.TooFewMembers,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.TooManyMembers,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1, 2, 3, 4)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.MemberUnavailable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 0)).BlockReason, "ta sama osoba dwa razy");

            StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
            state.Residents[1].Statuses.Add(new ResidentStatus(exhaustion, null));
            Assert.AreEqual(ExpeditionBlockReason.MemberUnavailable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, North, 0, 1)).BlockReason, "Wyczerpanie");
        }

        [Test]
        public void Block_NotEnoughSuppliesAndOneExpeditionAtATime()
        {
            GameState poor = EveningState(food: 7);
            Assert.AreEqual(ExpeditionBlockReason.NotEnoughSupplies,
                ExpeditionRules.Estimate(poor, Plan(MissionType.Mapping, North, 0, 1)).BlockReason);

            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, North, 0, 1));
            Assert.AreEqual(ExpeditionBlockReason.TooManyExpeditions,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, new GridPosition(1, 2), 2, 3)).BlockReason);
        }

        // GDD 6.2, 5.7: szansa wg zagrożenia, Tropiciel w ekipie o połowę mniej.
        [TestCase(ThreatLevel.Low, false, 0.10f)]
        [TestCase(ThreatLevel.Medium, false, 0.20f)]
        [TestCase(ThreatLevel.High, false, 0.35f)]
        [TestCase(ThreatLevel.High, true, 0.175f)]
        public void AccidentChance_ByThreat_TrackerHalves(ThreatLevel threat, bool tracker, float expected)
        {
            GameState state = EveningState();
            if (tracker)
                TestHelpers.SetTrait(state, 1, "tracker");

            Assert.AreEqual(expected, ExpeditionRules.AccidentChance(state, threat, new[] { 0, 1 }), 0.0001f);
        }

        // ---------- komendy ----------

        [Test]
        public void Plan_TakesSupplies_UndoReturnsThem()
        {
            GameState state = EveningState();
            var command = new PlanExpeditionCommand(Plan(MissionType.Mapping, North, 0, 1));

            command.Execute(state);
            Assert.AreEqual(72, state.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(72, state.Storehouse.Water.CurrentAmount);
            Assert.AreEqual(1, state.Expeditions.Count);

            command.Undo(state);
            Assert.AreEqual(80, state.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(80, state.Storehouse.Water.CurrentAmount);
            CollectionAssert.IsEmpty(state.Expeditions);
        }

        [Test]
        public void Cancel_BeforeDeparture_ReturnsSupplies_NotAfterDeparture()
        {
            GameState state = EveningState();
            Expedition expedition = Send(state, Plan(MissionType.Mapping, North, 0, 1));
            var cancel = new CancelExpeditionCommand(expedition.Id);

            cancel.Execute(state);
            Assert.AreEqual(80, state.Storehouse.Food.CurrentAmount);
            CollectionAssert.IsEmpty(state.Expeditions);

            cancel.Undo(state);
            Assert.AreEqual(72, state.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(1, state.Expeditions.Count);

            PhaseSystem.NextPhase(state);
            Assert.IsFalse(CancelExpeditionCommand.CanCancel(state, expedition), "ekipa juz wyruszyla");
        }

        // Partia testowa: po odwołaniu tę samą wyprawę (cel, ekipa, zapas) da się wysłać ponownie, także po wczytaniu gry.
        [Test]
        public void Cancel_ThenSamePlanCanBeSentAgain()
        {
            // Zapis wymaga SeededRandom (stan generatora).
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3), content: TestHelpers.NoEventsContent(),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            var plan = PlanWithReserve(MissionType.Mapping, North, 0, 1);
            Expedition expedition = Send(state, plan);
            ExpeditionPlan restored = SaveMapper.ToState(SaveMapper.ToData(state), state.Content).Expeditions[0].ToPlan();

            new CancelExpeditionCommand(expedition.Id).Execute(state);

            Assert.AreEqual(plan.Target, restored.Target);
            Assert.AreEqual(plan.Mission, restored.Mission);
            CollectionAssert.AreEqual(plan.MemberIds, restored.MemberIds);
            Assert.IsTrue(restored.ExtraSupplyDay);
            Assert.IsTrue(ExpeditionRules.Estimate(state, restored).CanSend);
            Send(state, restored);
            Assert.AreEqual(1, state.Expeditions.Count);
        }

        // ---------- przebieg ----------

        [Test]
        public void Mapping_FullCycle_TeamAwayAllDay_SectorMappedInEvening()
        {
            GameState state = EveningState();
            Expedition expedition = Send(state, Plan(MissionType.Mapping, North, 0, 1));

            PhaseSystem.NextPhase(state); // rano dnia 2
            StringAssert.Contains("wyruszyla", state.EventLog.Entries[state.EventLog.Entries.Count - 1].Text);
            PhaseSystem.NextPhase(state); // dzień

            Assert.AreEqual(0, AssignmentRules.AvailablePoints(state, state.Residents[0]));
            Assert.AreEqual(AssignBlockReason.OnExpedition, AssignmentRules.BlockReason(state, 0, "farm"));
            Assert.AreEqual(3, AssignmentRules.AvailablePoints(state, state.Residents[2]));
            Assert.AreEqual(12, ConsumptionRules.NeededFood(state), "z magazynu je 3 osoby z 5");

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsTrue(expedition.Result.Mapped);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.AreEqual(SectorState.Mapped, state.Labyrinth.Get(North).State);
            Assert.AreEqual(3, state.Residents[0].Experience);
            Assert.AreEqual(0, state.Residents[2].Experience);
            CollectionAssert.Contains(ExpeditionRules.ReturnedToday(state), expedition);

            NextDay(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(3, AssignmentRules.AvailablePoints(state, state.Residents[0]), "wrocil: znowu pracuje");
        }

        [Test]
        public void Gathering_BringsLootToStorehouse_SectorExplored()
        {
            GameState state = EveningState();
            state.Labyrinth.Get(North).State = SectorState.Mapped;
            int stone = state.Storehouse.Stone.CurrentAmount;
            Expedition expedition = Send(state, Plan(MissionType.Gathering, North, 0, 1));

            NextDay(state);

            Assert.AreEqual(12, expedition.Result.LootFound, "FakeRandom: 6 na osobe");
            Assert.AreEqual(stone + 12, state.Storehouse.Stone.CurrentAmount);
            Assert.AreEqual(28, state.Labyrinth.Get(North).LootRemaining);
            Assert.AreEqual(SectorState.Explored, state.Labyrinth.Get(North).State);
        }

        [Test]
        public void Gathering_CappedByLootLeftInSector()
        {
            GameState state = EveningState(labyrinth: TestHelpers.OpenLabyrinth(lootAmount: 5));
            state.Labyrinth.Get(North).State = SectorState.Mapped;
            Expedition expedition = Send(state, Plan(MissionType.Gathering, North, 0, 1));

            NextDay(state);

            Assert.AreEqual(5, expedition.Result.LootFound);
            Assert.AreEqual(0, state.Labyrinth.Get(North).LootRemaining);
        }

        // Wypadek mieszczący się w zapasie czasu: ekipa i tak wraca tego wieczoru.
        [Test]
        public void Accident_WithinBudget_ReturnsSameEvening()
        {
            var random = new FakeRandom { ChanceResult = true };
            GameState state = EveningState(random);
            Expedition expedition = Send(state, Plan(MissionType.Mapping, North, 0, 1));

            NextDay(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsTrue(expedition.Result.Accident);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.AreEqual(6, expedition.TimeSpent, "3 + 3 za zgubienie drogi");
        }

        // Wypadek ponad budżet: nieplanowany nocleg (Zmęczenie), powrót dzień później; bez zapasu na dodatkowy
        // dzień drugiego wieczoru brakuje jedzenia (Głód).
        [Test]
        public void Accident_OverBudget_ExtraNight_HungerWithoutReserve()
        {
            var random = new FakeRandom { ChanceResult = true };
            GameState state = EveningState(random);
            state.Config.TravelTimePerSector = 4; // 4 + 1 + 4 = 9, z wypadkiem 12 > 10
            Expedition expedition = Send(state, Plan(MissionType.Mapping, North, 0, 1));

            NextDay(state);

            Assert.IsFalse(expedition.IsFinished);
            Assert.AreEqual(3, expedition.ReturnDay);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Fatigue));
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Hunger), "pierwszy dzien: zapasy byly");

            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(0, AssignmentRules.AvailablePoints(state, state.Residents[0]), "dzien 3: dalej w labiryncie");
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(1, expedition.Result.Nights);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Hunger));
            Assert.AreEqual(SectorState.Mapped, state.Labyrinth.Get(North).State);
        }

        [Test]
        public void Accident_OverBudget_ReserveDayPreventsHunger()
        {
            var random = new FakeRandom { ChanceResult = true };
            GameState state = EveningState(random);
            state.Config.TravelTimePerSector = 4;
            Expedition expedition = Send(state, PlanWithReserve(MissionType.Mapping, North, 0, 1));

            NextDay(state);
            NextDay(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Hunger));
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Thirst));
            Assert.AreEqual(0, expedition.Result.FoodReturned);
        }

        // Niezjedzony zapas wraca do magazynu.
        [Test]
        public void Return_UnusedSuppliesGoBackToStorehouse()
        {
            GameState state = EveningState();
            Expedition expedition = Send(state, PlanWithReserve(MissionType.Mapping, North, 0, 1));

            NextDay(state);

            Assert.AreEqual(8, expedition.Result.FoodReturned);
            Assert.AreEqual(8, expedition.Result.WaterReturned);
        }

        // Planowany nocleg: noc w labiryncie daje Zmęczenie, zapasy starczają na oba dni.
        [Test]
        public void PlannedNight_FatigueButNoHunger()
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 5;
            Expedition expedition = Send(state, Plan(MissionType.Mapping, North, 0, 1));

            NextDay(state);
            Assert.IsFalse(expedition.IsFinished);
            Assert.IsTrue(StatusRules.Has(state.Residents[1], StatusIds.Fatigue));

            NextDay(state);
            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(1, expedition.Result.Nights);
            Assert.IsFalse(StatusRules.Has(state.Residents[1], StatusIds.Hunger));
        }

        // Prognoza po zaplanowaniu: jutro z magazynu je tylko osada (ekipa ma własne zapasy).
        [Test]
        public void Forecast_AfterPlanning_TeamDoesNotEatFromStorehouse()
        {
            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, North, 0, 1));

            Assert.AreEqual(20, ConsumptionRules.NeededFood(state), "dzis wieczorem jedli wszyscy");
            Assert.AreEqual(12, ConsumptionRules.NeededFood(state, 1));
            Assert.AreEqual(3, ExpeditionRules.AtHome(state, 1).Count);
        }

        // Prognoza wieczorem zaczyna się od jutra: zgodna z tym, co naprawdę zostanie po następnym wieczorze.
        [Test]
        public void Forecast_InEvening_MatchesNextEvening()
        {
            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, North, 0, 1));
            int predicted = ResourceForecastSystem.ForecastFood(state).TomorrowAmount;

            NextDay(state);

            Assert.AreEqual(predicted, state.Storehouse.Food.CurrentAmount);
        }

        [Test]
        public void Rations_TeamNotInFeedingOrder()
        {
            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, North, 0, 1));
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            List<Resident> order = RationRules.FeedingOrder(state);

            Assert.AreEqual(3, order.Count);
            Assert.IsFalse(RationRules.CanToggleRation(state, 0));
        }
    }
}
