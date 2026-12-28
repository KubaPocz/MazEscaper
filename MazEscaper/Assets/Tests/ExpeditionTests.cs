using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Labirynt otwarty (OpenLabyrinth): Near w odległości 1, Beyond w odległości 2.
    // Treść bez wydarzeń i zdarzeń w labiryncie (te: ExpeditionEventTests).
    public class ExpeditionTests
    {
        private const int Near = TestHelpers.Near;
        private const int Beyond = TestHelpers.Beyond;

        private static GameState EveningState(FakeRandom random = null, int food = 80, int water = 80, Labyrinth labyrinth = null)
        {
            GameState state = TestHelpers.MakeState(food, water, random: random ?? new FakeRandom(),
                content: TestHelpers.NoEventsContent(), labyrinth: labyrinth ?? TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            return state;
        }

        private static ExpeditionPlan Plan(MissionType mission, int target, params int[] members)
        {
            return new ExpeditionPlan(mission, target, members);
        }

        private static ExpeditionPlan PlanWithReserve(MissionType mission, int target, params int[] members)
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

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1));

            Assert.AreEqual(ExpeditionBlockReason.None, estimate.BlockReason);
            Assert.AreEqual(1, estimate.TravelTime);
            Assert.AreEqual(1, estimate.ActionTime);
            Assert.AreEqual(3, estimate.TotalTime);
            Assert.AreEqual(1, estimate.Days);
            Assert.AreEqual(8, estimate.Food);
            Assert.AreEqual(8, estimate.Water);
            Assert.AreEqual(2, estimate.DepartureDay);
            Assert.AreEqual(2, estimate.ReturnDay);
        }

        [Test]
        public void Estimate_GatheringKnownSector_TimeAndLootRange()
        {
            GameState state = EveningState(labyrinth: TestHelpers.OpenLabyrinth(threat: ThreatLevel.Medium, lootAmount: 15));
            state.Labyrinth.Get(Near).State = SectorState.Mapped;

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, Near, 0, 1));

            Assert.AreEqual(ExpeditionBlockReason.None, estimate.BlockReason);
            Assert.AreEqual(4, estimate.TotalTime, "1 + 2 przeszukanie + 1");
            Assert.AreEqual(12, estimate.LootMin, "2 osoby x 6");
            Assert.AreEqual(15, estimate.LootMax, "2 x 10 = 20, ale w sektorze zostalo 15");
        }

        // GDD 3.5: ponad budżet = nocleg, dwa dni i zapasy na dwa dni.
        [Test]
        public void Estimate_OverBudget_TwoDaysAndDoubleSupplies()
        {
            GameState state = EveningState();
            state.Config.TravelTimePerSector = 5;

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1));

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
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1)).BlockReason);
        }

        [Test]
        public void Estimate_ExtraSupplyDay_PacksOneMoreDay()
        {
            GameState state = EveningState();

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, PlanWithReserve(MissionType.Mapping, Near, 0, 1, 2));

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
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1)).BlockReason);
        }

        [Test]
        public void Block_TargetChecks()
        {
            GameState state = EveningState();
            Labyrinth labyrinth = state.Labyrinth;

            Assert.AreEqual(ExpeditionBlockReason.TargetIsBase,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Sector.BaseId, 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.UnknownTarget,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, 99, 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.TargetUnreachable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Beyond, 0, 1)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.NotMappedYet,
                ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, Near, 0, 1)).BlockReason);

            labyrinth.Get(Near).State = SectorState.Mapped;
            Assert.AreEqual(ExpeditionBlockReason.AlreadyMapped,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1)).BlockReason);

            labyrinth.Get(Near).LootRemaining = 0;
            Assert.AreEqual(ExpeditionBlockReason.NoLootLeft,
                ExpeditionRules.Estimate(state, Plan(MissionType.Gathering, Near, 0, 1)).BlockReason);
        }

        [Test]
        public void Block_CrewSizeAndAvailability()
        {
            GameState state = EveningState();

            Assert.AreEqual(ExpeditionBlockReason.TooFewMembers,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.TooManyMembers,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1, 2, 3, 4)).BlockReason);
            Assert.AreEqual(ExpeditionBlockReason.MemberUnavailable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 0)).BlockReason, "ta sama osoba dwa razy");

            StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
            state.Residents[1].Statuses.Add(new ResidentStatus(exhaustion, null));
            Assert.AreEqual(ExpeditionBlockReason.MemberUnavailable,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, Near, 0, 1)).BlockReason, "Wyczerpanie");
        }

        [Test]
        public void Block_NotEnoughSuppliesAndOneExpeditionAtATime()
        {
            GameState poor = EveningState(food: 7);
            Assert.AreEqual(ExpeditionBlockReason.NotEnoughSupplies,
                ExpeditionRules.Estimate(poor, Plan(MissionType.Mapping, Near, 0, 1)).BlockReason);

            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, Near, 0, 1));
            Assert.AreEqual(ExpeditionBlockReason.TooManyExpeditions,
                ExpeditionRules.Estimate(state, Plan(MissionType.Mapping, TestHelpers.Opposite, 2, 3)).BlockReason);
        }

        // ---------- komendy ----------

        [Test]
        public void Plan_TakesSupplies_UndoReturnsThem()
        {
            GameState state = EveningState();
            var command = new PlanExpeditionCommand(Plan(MissionType.Mapping, Near, 0, 1));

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
            Expedition expedition = Send(state, Plan(MissionType.Mapping, Near, 0, 1));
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
            var plan = PlanWithReserve(MissionType.Mapping, Near, 0, 1);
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
            Expedition expedition = Send(state, Plan(MissionType.Mapping, Near, 0, 1));

            PhaseSystem.NextPhase(state); // rano dnia 2
            StringAssert.Contains("wyruszyla", state.EventLog.Entries[state.EventLog.Entries.Count - 1].Text);
            PhaseSystem.NextPhase(state); // dzień

            Assert.AreEqual(0, AssignmentRules.AvailableDice(state, state.Residents[0]));
            Assert.AreEqual(AssignBlockReason.OnExpedition, AssignmentRules.BlockReasonAny(state, 0, "farm"));
            Assert.AreEqual(3, AssignmentRules.AvailableDice(state, state.Residents[2]));
            Assert.AreEqual(12, ConsumptionRules.NeededFood(state), "z magazynu je 3 osoby z 5");

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsTrue(expedition.Result.Mapped);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.AreEqual(SectorState.Mapped, state.Labyrinth.Get(Near).State);
            Assert.AreEqual(state.Config.DepositPerSector, expedition.Result.DepositGain);
            StringAssert.Contains($"zostalo {state.Deposits.Left("quarry")}", UiExpeditionText.Result(state, expedition), "raport mowi, ze zloze uroslo");
            Assert.AreEqual(3, state.Residents[0].Experience);
            Assert.AreEqual(0, state.Residents[2].Experience);
            CollectionAssert.Contains(ExpeditionRules.ReturnedToday(state), expedition);

            NextDay(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(3, AssignmentRules.AvailableDice(state, state.Residents[0]), "wrocil: znowu pracuje");
        }

        [Test]
        public void Gathering_BringsLootToStorehouse_SectorExplored()
        {
            GameState state = EveningState();
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            int stone = state.Storehouse.Stone.CurrentAmount;
            Expedition expedition = Send(state, Plan(MissionType.Gathering, Near, 0, 1));

            NextDay(state);

            Assert.AreEqual(12, expedition.Result.LootFound, "FakeRandom: 6 na osobe");
            Assert.AreEqual(stone + 12, state.Storehouse.Stone.CurrentAmount);
            Assert.AreEqual(28, state.Labyrinth.Get(Near).LootRemaining);
            Assert.AreEqual(SectorState.Explored, state.Labyrinth.Get(Near).State);
        }

        [Test]
        public void Gathering_CappedByLootLeftInSector()
        {
            GameState state = EveningState(labyrinth: TestHelpers.OpenLabyrinth(lootAmount: 5));
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            Expedition expedition = Send(state, Plan(MissionType.Gathering, Near, 0, 1));

            NextDay(state);

            Assert.AreEqual(5, expedition.Result.LootFound);
            Assert.AreEqual(0, state.Labyrinth.Get(Near).LootRemaining);
        }

        // Nieplanowany nocleg (zdarzenie Zapada noc przesuwa powrót): Zmęczenie; bez zapasu na dodatkowy dzień
        // drugiego wieczoru brakuje jedzenia (Głód).
        [Test]
        public void ExtraNight_HungerWithoutReserve()
        {
            GameState state = EveningState();
            Expedition expedition = Send(state, Plan(MissionType.Mapping, Near, 0, 1));
            PhaseSystem.NextPhase(state);
            expedition.ReturnDay++;
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsFalse(expedition.IsFinished);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Fatigue));
            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Hunger), "pierwszy dzien: zapasy byly");

            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(0, AssignmentRules.AvailableDice(state, state.Residents[0]), "dzien 3: dalej w labiryncie");
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(1, expedition.Result.Nights);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Hunger));
            Assert.AreEqual(SectorState.Mapped, state.Labyrinth.Get(Near).State);
        }

        [Test]
        public void ExtraNight_ReserveDayPreventsHunger()
        {
            GameState state = EveningState();
            Expedition expedition = Send(state, PlanWithReserve(MissionType.Mapping, Near, 0, 1));
            PhaseSystem.NextPhase(state);
            expedition.ReturnDay++;
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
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
            Expedition expedition = Send(state, PlanWithReserve(MissionType.Mapping, Near, 0, 1));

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
            Expedition expedition = Send(state, Plan(MissionType.Mapping, Near, 0, 1));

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
            Send(state, Plan(MissionType.Mapping, Near, 0, 1));

            Assert.AreEqual(20, ConsumptionRules.NeededFood(state), "dzis wieczorem jedli wszyscy");
            Assert.AreEqual(12, ConsumptionRules.NeededFood(state, 1));
            Assert.AreEqual(3, ExpeditionRules.AtHome(state, 1).Count);
        }

        // Prognoza wieczorem zaczyna się od jutra: zgodna z tym, co naprawdę zostanie po następnym wieczorze.
        [Test]
        public void Forecast_InEvening_MatchesNextEvening()
        {
            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, Near, 0, 1));
            int predicted = ResourceForecastSystem.ForecastFood(state).TomorrowAmount;

            NextDay(state);

            Assert.AreEqual(predicted, state.Storehouse.Food.CurrentAmount);
        }

        [Test]
        public void Rations_TeamNotInFeedingOrder()
        {
            GameState state = EveningState();
            Send(state, Plan(MissionType.Mapping, Near, 0, 1));
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            List<Resident> order = RationRules.FeedingOrder(state);

            Assert.AreEqual(3, order.Count);
            Assert.IsFalse(RationRules.CanToggleRation(state, 0));
        }
    }
}
