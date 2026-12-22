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
    /// - Decyzje w labiryncie: opcja o najlepszej wartości oczekiwanej (OptionValue).
    /// Racji nie wybiera (domyślna kolejność jedzenia z RationRules).
    /// Wybór sektora do zmapowania daje strategia eksploracji (domyślnie BlindExploration, czyli wiedza gracza).
    /// </summary>
    public class SimpleBot : IBot
    {
        public const int DefaultReserveDays = 2;

        private readonly IExplorationPolicy exploration;
        private readonly int reserveDays;

        public SimpleBot(IExplorationPolicy exploration = null, int reserveDays = DefaultReserveDays)
        {
            this.exploration = exploration ?? new BlindExploration();
            this.reserveDays = reserveDays;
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
                yield return new ResolveExpeditionEventCommand(waiting.Id, BestOption(state, waiting).Id);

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

            List<int> crew = Crew(state);
            if (crew == null)
                return null;

            foreach (ExpeditionPlan plan in Candidates(state, crew))
            {
                ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
                if (estimate.CanSend && LeavesReserve(state, estimate))
                    return plan;
            }
            return null;
        }

        private IEnumerable<ExpeditionPlan> Candidates(GameState state, List<int> crew)
        {
            Labyrinth labyrinth = state.Labyrinth;
            Sector exit = EscapeRules.Find(labyrinth, SectorLocation.Exit);
            if (exit != null && EscapeRules.IsExitOpen(state))
                yield return new ExpeditionPlan(MissionType.Escape, exit.Position, crew);

            Sector chamber = EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.IsKnown && chamber.HasEscapeElement)
                yield return new ExpeditionPlan(MissionType.Gathering, chamber.Position, crew);

            foreach (Sector sector in MappingTargets(state, crew))
                yield return new ExpeditionPlan(MissionType.Mapping, sector.Position, crew);

            ResourceType needed = Urgency(state, ResourceType.Food) <= Urgency(state, ResourceType.Water)
                ? ResourceType.Food : ResourceType.Water;
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.IsKnown && !sector.IsBase && sector.LootRemaining > 0 && sector.LootResource == needed)
                    yield return new ExpeditionPlan(MissionType.Gathering, sector.Position, crew);
            }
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
                ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, new ExpeditionPlan(MissionType.Mapping, sector.Position, crew));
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

        // Po spakowaniu zapasów magazyn wytrzyma reserveDays dni zużycia osady.
        private bool LeavesReserve(GameState state, ExpeditionEstimate estimate)
        {
            int food = state.Storehouse.Food.CurrentAmount - estimate.Food;
            int water = state.Storehouse.Water.CurrentAmount - estimate.Water;
            return food >= ConsumptionRules.NeededFood(state) * reserveDays
                && water >= ConsumptionRules.NeededWater(state) * reserveDays;
        }

        // Ekipa minimalna: najpierw cechy przydatne w labiryncie, potem ci, których praca w osadzie mniej znaczy.
        private static List<int> Crew(GameState state)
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
            for (int i = 0; i < state.Config.MinCrewSize; i++)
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
            if (trait.ExpeditionAccidentPercent < 0)
                return 3;
            if (trait.Id == "tough")
                return 2;
            if (trait.FoodPipBonus > 0 || trait.WaterPipBonus > 0)
                return -1;
            return 0;
        }

        // ---------- decyzje w labiryncie ----------

        private static ExpeditionOptionDefinition BestOption(GameState state, Expedition expedition)
        {
            ExpeditionOptionDefinition best = null;
            double bestValue = double.MinValue;
            foreach (ExpeditionOptionDefinition option in expedition.PendingEvent.Definition.Options)
            {
                double value = OptionValue.Expected(state, expedition, option);
                if (value > bestValue)
                {
                    bestValue = value;
                    best = option;
                }
            }
            return best;
        }
    }
}
