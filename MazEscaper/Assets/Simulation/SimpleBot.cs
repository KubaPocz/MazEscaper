using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: prosty bot do balansu (Część 7). Gra rozsądnie, ale bez przewidywania:
    /// - Dzień: najpierw opieka nad rannymi (najniższa kość 4+), ognisko gdy dostępne, odpoczynek przed zmęczeniem
    ///   (najniższa kość), przerzut kości 1-2, reszta kości od najwyższej na stanowisko surowca, który skończy się
    ///   najszybciej (prognoza po każdej kości).
    /// - Wieczór: wyprawa, jeśli zostaje zapas na co najmniej ReserveDays dni (ostrożność gracza, domyślnie 3). Kolejność celów:
    ///   otwarte Wyjście, Komora z elementem, najdalszy osiągalny sektor do zmapowania (w jeden dzień, jeśli się da),
    ///   na końcu zbieranie surowca, którego brakuje.
    /// - Decyzje w labiryncie: opcja o najlepszej wartości po odjęciu wydanych kości (OptionValue), najtańszym zestawem kości.
    /// - Warsztat: Latarka albo Lina, której osada ma mniej (Plecak pomaga tylko w zbieraniu, a bot głównie mapuje); na wyprawę idzie to, co pomaga w danej misji
    ///   (Latarka tylko wtedy, gdy oszczędza nocleg albo zostaje mało czasu na zdarzenia).
    /// - Ekipa: minimalna; crewSize > minimum wysyła tylu ludzi na zbieranie i wyprawy z noclegiem, jeśli zapasów
    ///   zostaje o LargeCrewReserveDays dni więcej (pomiar, czy większa ekipa się opłaca).
    /// Racji nie wybiera (domyślna kolejność jedzenia z RationRules).
    /// Wybór sektora do zmapowania daje strategia eksploracji (domyślnie BlindExploration, czyli wiedza gracza).
    /// </summary>
    public class SimpleBot : IBot
    {
        public const int DefaultReserveDays = 2;
        // Poniżej tylu części bot szuka ich w znanych sektorach (jeden przedmiot).
        private const int PartsWanted = 4;
        private const int LargeCrewReserveDays = 2;
        private const int SpareTimeWanted = 3;

        private readonly IExplorationPolicy exploration;
        private readonly int reserveDays;
        private readonly int crewSize;

        public SimpleBot(IExplorationPolicy exploration = null, int reserveDays = DefaultReserveDays, int crewSize = 0)
        {
            this.exploration = exploration ?? new BlindExploration();
            this.reserveDays = reserveDays;
            this.crewSize = crewSize;
        }

        public string Name
        {
            get { return $"SimpleBot ({exploration.Name})"; }
        }

        public IEnumerable<ICommand> Commands(GameState state)
        {
            // Decyzje w labiryncie blokują fazę, więc są pierwsze w każdej fazie.
            Expedition waiting;
            while ((waiting = ExpeditionEventRules.PendingDecision(state)) != null)
                yield return BestChoice(state, waiting);

            if (state.Phase == Phase.Day)
            {
                foreach (ICommand command in Assign(state))
                    yield return command;
            }
            else if (state.Phase == Phase.Evening)
            {
                ExpeditionPlan plan = ChooseExpedition(state);
                if (plan != null)
                    yield return new PlanExpeditionCommand(plan);
            }
        }

        // ---------- przydział kości ----------

        private static IEnumerable<ICommand> Assign(GameState state)
        {
            // Dzień wolny najpierw: zajmuje cały dzień, więc nie da się go dodać po położeniu kości na pracy.
            foreach (Resident resident in DaysOff(state))
                yield return Suggested(state, resident, AssignmentPlan.RestId);

            ActionDefinition care = CareRules.CareAction(state.Content);
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (care != null && AssignmentRules.CanAssignAny(state, resident.Id, care.Id))
                    yield return Suggested(state, resident, care.Id);
            }

            string item = ScarcestItem(state);
            if (item != null && item != state.WorkshopItemId)
                yield return new SelectWorkshopItemCommand(item);

            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Care || !ActionRules.IsAvailable(state, action))
                    continue;
                foreach (Resident resident in ExpeditionRules.AtHome(state))
                {
                    if (AssignmentRules.CanAssignAny(state, resident.Id, action.Id))
                        yield return Suggested(state, resident, action.Id);
                }
            }

            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (ActivityRules.IsDayOff(state, resident.Id))
                    continue;

                int low;
                while ((low = LowRerollableDie(state, resident)) >= 0)
                    yield return new RerollDieCommand(resident.Id, low);

                while (AssignmentRules.FreeDiceCount(state, resident.Id) > 0)
                {
                    string target = BestPosition(state, resident);
                    if (target == null)
                        break;
                    yield return Suggested(state, resident, target);
                }
            }
        }

        // Przedmiot przydatny w każdej misji, którego osada ma najmniej (przy remisie wcześniejszy w treści).
        private static string ScarcestItem(GameState state)
        {
            string best = null;
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                bool everyMission = item.ExtraTime > 0 || item.ExtraDice > 0;
                if (everyMission && (best == null || state.Equipment.Count(item.Id) < state.Equipment.Count(best)))
                    best = item.Id;
            }
            return best;
        }

        // Co bierze ekipa z tego, co osada ma: Plecak tylko przy zbieraniu, Latarka tylko przy krótkim czasie.
        private static List<string> Gear(GameState state, MissionType mission, Sector target, List<int> crew)
        {
            ExpeditionEstimate bare = ExpeditionRules.Estimate(state, new ExpeditionPlan(mission, target.Position, crew));
            bool shortOfTime = bare.Days > 1 || bare.TimeLimit - bare.TotalTime < SpareTimeWanted;
            var gear = new List<string>();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                bool useful = item.ExtraDice > 0 || (item.LootPercent > 0 && mission == MissionType.Gathering)
                    || (item.ExtraTime > 0 && shortOfTime);
                if (useful && state.Equipment.Count(item.Id) > 0)
                    gear.Add(item.Id);
            }
            return gear;
        }

        private static AssignDieCommand Suggested(GameState state, Resident resident, string targetId)
        {
            return new AssignDieCommand(resident.Id, DiceRules.SuggestedDie(state, resident, targetId), targetId);
        }

        // Wolna kość z niskiego progu (1-2 oczka), gdy zostały przerzuty; -1, gdy nie ma.
        private static int LowRerollableDie(GameState state, Resident resident)
        {
            foreach (int die in DiceRules.FreeDice(state, resident.Id))
            {
                if (DiceRules.CanReroll(state, resident.Id, die)
                    && DiceRules.Tier(state.Config, DiceRules.RawValue(state, resident.Id, die)) == DieTier.Low)
                    return die;
            }
            return -1;
        }

        // Kto ma dziś wolne: kto i tak nie może pracować, a z potrzebujących najwyżej tylu, żeby osada pracowała na zmiany
        // (wszyscy naraz na dniu wolnym = dzień bez produkcji).
        private static List<Resident> DaysOff(GameState state)
        {
            var off = new List<Resident>();
            var waiting = new List<Resident>();
            int home = 0;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                home++;
                if (!AssignmentRules.CanAssignAny(state, resident.Id, AssignmentPlan.RestId))
                    continue;
                if (BestPosition(state, resident) == null)
                    off.Add(resident);
                else if (NeedsRest(state, resident))
                    waiting.Add(resident);
            }
            waiting.Sort((a, b) => RestUrgency(state, a) != RestUrgency(state, b)
                ? RestUrgency(state, b).CompareTo(RestUrgency(state, a))
                : a.Id.CompareTo(b.Id));
            int shift = (home + state.Config.FatigueWorkDaysThreshold - 1) / state.Config.FatigueWorkDaysThreshold;
            for (int i = 0; i < waiting.Count && off.Count < shift; i++)
                off.Add(waiting[i]);
            return off;
        }

        // Dzień wolny kosztuje cały dzień produkcji, więc dopiero gdy coś naprawia: Zmęczenie i Wyczerpanie (zmęczony
        // traci przez to o kość mniej niż wypoczęty) albo stres, który już psuje kości.
        private static bool NeedsRest(GameState state, Resident resident)
        {
            return StressRules.PipPenalty(state.Config, resident) > 0
                || HealsByRest(resident);
        }

        // Więcej = pilniej: Zmęczenie grozi Wyczerpaniem, stres psuje kości i zamyka wyprawy, potem seria pracy.
        private static int RestUrgency(GameState state, Resident resident)
        {
            int urgency = resident.ConsecutiveWorkDays + 2 * resident.Stress;
            return HealsByRest(resident) ? urgency + 5 : urgency;
        }

        private static bool HealsByRest(Resident resident)
        {
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.RestDaysToRemove.HasValue)
                    return true;
            }
            return false;
        }

        // Stanowisko surowca, który według prognozy skończy się najszybciej.
        private static string BestPosition(GameState state, Resident resident)
        {
            string best = null;
            double bestUrgency = double.MaxValue;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (!AssignmentRules.CanAssignAny(state, resident.Id, position.Id))
                    continue;
                double urgency = Urgency(state, position.Resource);
                if (urgency < bestUrgency)
                {
                    bestUrgency = urgency;
                    best = position.Id;
                }
            }
            return best;
        }

        // Mniej = pilniej: dni do końca zapasu, a gdy zapas nie maleje, zapas w dniach zużycia (dalej od zera).
        private static double Urgency(GameState state, ResourceType resource)
        {
            ResourceForecast forecast = resource == ResourceType.Food
                ? ResourceForecastSystem.ForecastFood(state)
                : ResourceForecastSystem.ForecastWater(state);
            if (forecast.DaysToEmpty.HasValue)
                return forecast.DaysToEmpty.Value;
            int need = Math.Max(1, resource == ResourceType.Food ? ConsumptionRules.NeededFood(state) : ConsumptionRules.NeededWater(state));
            return 1000.0 + (double)forecast.TomorrowAmount / need;
        }

        // ---------- wyprawy ----------

        private ExpeditionPlan ChooseExpedition(GameState state)
        {
            if (state.IsOver || ExpeditionRules.ActiveCount(state) >= state.Config.MaxActiveExpeditions)
                return null;

            List<int> crew = Crew(state, state.Config.MinCrewSize);
            if (crew == null)
                return null;

            foreach (ExpeditionPlan plan in Candidates(state, crew))
            {
                ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
                if (!estimate.CanSend || !LeavesReserve(state, estimate, reserveDays))
                    continue;
                return LargerCrew(state, plan, estimate) ?? plan;
            }
            return null;
        }

        private ExpeditionPlan LargerCrew(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            if (crewSize <= state.Config.MinCrewSize || (plan.Mission != MissionType.Gathering && estimate.Days == 1))
                return null;
            var larger = new ExpeditionPlan(plan.Mission, plan.Target, Crew(state, crewSize), plan.ExtraSupplyDay, plan.EquipmentIds);
            ExpeditionEstimate largerEstimate = ExpeditionRules.Estimate(state, larger);
            return largerEstimate.CanSend && LeavesReserve(state, largerEstimate, reserveDays + LargeCrewReserveDays) ? larger : null;
        }

        private IEnumerable<ExpeditionPlan> Candidates(GameState state, List<int> crew)
        {
            Labyrinth labyrinth = state.Labyrinth;
            Sector exit = EscapeRules.Find(labyrinth, SectorLocation.Exit);
            if (exit != null && EscapeRules.IsExitOpen(state))
                yield return Plan(state, MissionType.Escape, exit, crew);

            Sector chamber = EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.IsKnown && chamber.HasEscapeElement)
                yield return Plan(state, MissionType.Gathering, chamber, crew);

            // Bez części nie ma wyposażenia: jedno zbieranie w znanym, bliskim sektorze (powrót tego samego dnia).
            if (state.Storehouse.Parts.CurrentAmount < PartsWanted && !HasGear(state))
            {
                foreach (Sector sector in labyrinth.All)
                {
                    if (!sector.IsKnown || sector.IsBase || sector.LootRemaining <= 0 || sector.LootResource != ResourceType.Parts)
                        continue;
                    ExpeditionPlan plan = Plan(state, MissionType.Gathering, sector, crew);
                    if (ExpeditionRules.Estimate(state, plan).Days == 1)
                        yield return plan;
                }
            }

            foreach (Sector sector in MappingTargets(state, crew))
                yield return Plan(state, MissionType.Mapping, sector, crew);

            ResourceType needed = Urgency(state, ResourceType.Food) <= Urgency(state, ResourceType.Water)
                ? ResourceType.Food : ResourceType.Water;
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.IsKnown && !sector.IsBase && sector.LootRemaining > 0 && sector.LootResource == needed)
                    yield return Plan(state, MissionType.Gathering, sector, crew);
            }
        }

        private static ExpeditionPlan Plan(GameState state, MissionType mission, Sector target, List<int> crew)
        {
            return new ExpeditionPlan(mission, target.Position, crew, false, Gear(state, mission, target, crew));
        }

        private static bool HasGear(GameState state)
        {
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (state.Equipment.Count(item.Id) > 0)
                    return true;
            }
            return false;
        }

        // Granica mapy: najpierw cele osiągalne w jeden dzień, w nich wg strategii eksploracji.
        private List<Sector> MappingTargets(GameState state, List<int> crew)
        {
            var targets = new List<(Sector sector, int days, double priority)>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!LabyrinthRules.IsFrontier(state.Labyrinth, sector))
                    continue;
                int? path = LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Position);
                if (!path.HasValue)
                    continue;
                ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, Plan(state, MissionType.Mapping, sector, crew));
                targets.Add((sector, estimate.Days, exploration.Priority(state, sector)));
            }
            bool daysFirst = exploration.PreferOneDayTrips;
            targets.Sort((a, b) => daysFirst && a.days != b.days ? a.days.CompareTo(b.days)
                : a.priority != b.priority ? a.priority.CompareTo(b.priority)
                : a.days != b.days ? a.days.CompareTo(b.days)
                : a.sector.Position.Y != b.sector.Position.Y ? a.sector.Position.Y.CompareTo(b.sector.Position.Y)
                : a.sector.Position.X.CompareTo(b.sector.Position.X));
            return targets.ConvertAll(t => t.sector);
        }

        // Po spakowaniu zapasów magazyn wytrzyma days dni zużycia osady.
        private bool LeavesReserve(GameState state, ExpeditionEstimate estimate, int days)
        {
            int food = state.Storehouse.Food.CurrentAmount - estimate.Food;
            int water = state.Storehouse.Water.CurrentAmount - estimate.Water;
            return food >= ConsumptionRules.NeededFood(state) * days
                && water >= ConsumptionRules.NeededWater(state) * days;
        }

        // Ekipa tej wielkości (albo mniejsza, gdy brak chętnych): najpierw cechy przydatne w labiryncie, potem ci, których praca w osadzie mniej znaczy.
        private static List<int> Crew(GameState state, int size)
        {
            int departure = state.CurrentDay + 1;
            int lastDay = departure + state.Config.ExpeditionDurationWithNightDays - 1;
            var candidates = new List<Resident>();
            foreach (Resident resident in state.Residents)
            {
                if (ExpeditionRules.CanJoin(state, resident.Id, departure, lastDay))
                    candidates.Add(resident);
            }
            if (candidates.Count < state.Config.MinCrewSize)
                return null;

            candidates.Sort((a, b) => CrewScore(state, b).CompareTo(CrewScore(state, a)) != 0
                ? CrewScore(state, b).CompareTo(CrewScore(state, a))
                : a.Id.CompareTo(b.Id));
            var crew = new List<int>();
            for (int i = 0; i < Math.Min(candidates.Count, size); i++)
                crew.Add(candidates[i].Id);
            return crew;
        }

        // Zmęczony w labiryncie nie odpoczywa, więc wraca wyczerpany: idzie tylko, gdy nie ma innych.
        private static int CrewScore(GameState state, Resident resident)
        {
            int fresh = NeedsRest(state, resident) ? -10 : 0;
            return fresh + TraitScore(resident);
        }

        private static int TraitScore(Resident resident)
        {
            TraitDefinition trait = resident.Trait;
            if (trait == null)
                return 0;
            if (trait.Id == "tracker")
                return 3;
            if (trait.Id == "tough")
                return 2;
            if (trait.FoodPipBonus > 0 || trait.WaterPipBonus > 0)
                return -1;
            return 0;
        }

        // ---------- decyzje w labiryncie ----------

        private static ResolveExpeditionEventCommand BestChoice(GameState state, Expedition expedition)
        {
            ExpeditionEventInstance pending = expedition.PendingEvent;
            bool moreAhead = expedition.Events[expedition.Events.Count - 1] != pending;
            string bestId = null;
            List<int> bestDice = null;
            double bestValue = double.MinValue;
            foreach (ExpeditionOptionDefinition option in pending.Definition.Options)
            {
                if (ExpeditionEventRules.OptionBlockReason(state, expedition, option) != ExpeditionChoiceBlockReason.None)
                    continue;
                List<int> dice = ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option));
                int pips = 0;
                foreach (int index in dice)
                    pips += expedition.Dice.Dice[index].Value;
                double value = OptionValue.Net(option, pips, moreAhead);
                if (value > bestValue)
                {
                    bestValue = value;
                    bestId = option.Id;
                    bestDice = dice;
                }
            }
            return new ResolveExpeditionEventCommand(expedition.Id, bestId, bestDice);
        }
    }
}
