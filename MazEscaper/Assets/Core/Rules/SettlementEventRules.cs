using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wydarzeń w osadzie (GDD 4.9):
    /// - które wydarzenia trwają w danym dniu i jakie dają modyfikatory produkcji i zużycia;
    /// - które mogą zostać wylosowane (warunek, bez dwóch negatywnych dzień po dniu, bez powtórki trwającego);
    /// - czy ktoś dziś na nie odpowiada (np. Ognisko na Mroźną noc) albo czy chroni ulepszenie osady i ile skutku zostaje;
    /// - ryzyko wydarzeń warunkowych do pokazania graczowi.
    /// Dzień liczony jako przesunięcie od dziś (0 = dziś), żeby prognoza mogła pytać o kolejne dni.
    /// Zmienia: nic.
    /// </summary>
    public static class SettlementEventRules
    {
        public static List<SettlementEvent> ActiveOn(GameState state, int day)
        {
            var result = new List<SettlementEvent>();
            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                if (settlementEvent.IsActiveOn(day))
                    result.Add(settlementEvent);
            }
            return result;
        }

        public static List<SettlementEvent> ActiveToday(GameState state)
        {
            return ActiveOn(state, state.CurrentDay);
        }

        // Zapowiedziane na przyszłość (zaczynają się po dzisiejszym dniu).
        public static List<SettlementEvent> Announced(GameState state)
        {
            var result = new List<SettlementEvent>();
            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                if (settlementEvent.StartDay > state.CurrentDay)
                    result.Add(settlementEvent);
            }
            return result;
        }

        public static int ProductionPercent(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (SettlementEvent settlementEvent in ActiveOn(state, state.CurrentDay + dayOffset))
                total += ProductionPercent(state, settlementEvent.Definition, resource);
            return total;
        }

        public static int ConsumptionPercent(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (SettlementEvent settlementEvent in ActiveOn(state, state.CurrentDay + dayOffset))
                total += IsNeutralized(state, settlementEvent.Definition) ? 0 : settlementEvent.Definition.ConsumptionPercent(resource);
            return total;
        }

        // Zmiana produkcji z jednego wydarzenia w tej osadzie: ulepszenie może osłabić karę (Cysterna w Suszę).
        public static int ProductionPercent(GameState state, SettlementEventDefinition definition, ResourceType resource)
        {
            int percent = definition.ProductionPercent(resource);
            if (percent >= 0)
                return percent;
            return SettlementUpgradeRules.IsImmune(state, definition.Id) ? 0
                : percent * (100 - SettlementUpgradeRules.SoftenPercent(state, definition.Id)) / 100;
        }

        // Jaka część zapasu żywności przepadnie wieczorem tego dnia (Szczury; mniej, gdy ktoś je łapie).
        public static int FoodLossPercent(GameState state, int dayOffset = 0)
        {
            int total = 0;
            foreach (SettlementEvent settlementEvent in ActiveOn(state, state.CurrentDay + dayOffset))
                total += FoodLossPercent(state, settlementEvent.Definition);
            return System.Math.Min(100, total);
        }

        public static int FoodLossPercent(GameState state, SettlementEventDefinition definition)
        {
            if (SettlementUpgradeRules.IsImmune(state, definition.Id))
                return 0;
            return IsCountered(state, definition) ? definition.CounteredFoodLossPercent : definition.FoodLossPercent;
        }

        // Ile osób dostanie wieczorem status z tego wydarzenia (Zatrucie).
        public static int StatusCount(GameState state, SettlementEventDefinition definition)
        {
            if (definition.EveningStatusId == null || SettlementUpgradeRules.IsImmune(state, definition.Id))
                return 0;
            return IsCountered(state, definition) ? definition.CounteredStatusCount : definition.EveningStatusCount;
        }

        public static bool IsConditionMet(GameState state, SettlementEventDefinition definition)
        {
            return EventConditions.For(definition.Condition).IsMet(state);
        }

        // Negatywne wydarzenie nie może zacząć się dzień po dniu z innym negatywnym (GDD 4.9).
        // Zapowiadane zaczyna się jutro, więc dla niego sprawdzamy też dziś.
        public static bool CanStart(GameState state, SettlementEventDefinition definition)
        {
            if (!IsConditionMet(state, definition))
                return false;

            int startDay = StartDayFor(state, definition);
            foreach (SettlementEvent other in state.SettlementEvents)
            {
                if (other.Definition.Id == definition.Id && other.LastDay >= state.CurrentDay - 1)
                    return false;
                if (definition.IsNegative && other.Definition.IsNegative && other.LastDay >= startDay - 1)
                    return false;
            }
            return true;
        }

        public static int StartDayFor(GameState state, SettlementEventDefinition definition)
        {
            return definition.Timing == EventTiming.Announced ? state.CurrentDay + 1 : state.CurrentDay;
        }

        public static List<SettlementEventDefinition> Candidates(GameState state)
        {
            var result = new List<SettlementEventDefinition>();
            foreach (SettlementEventDefinition definition in state.Content.Events)
            {
                if (CanStart(state, definition))
                    result.Add(definition);
            }
            return result;
        }

        // W drugiej części gry niektóre wydarzenia są częstsze (Mroźna noc, GDD 4.9).
        public static bool IsLate(GameState state)
        {
            return state.CurrentDay >= state.Config.LateEventsFromDay;
        }

        // Sytuacja startowa może zmienić wagę (Płytka studnia: Susza).
        private static int Weight(SettlementEventDefinition definition, bool late, StartingSituationDefinition situation)
        {
            return (late ? definition.LateWeight : definition.Weight) * SituationRules.EventWeightPercent(situation, definition.Id) / 100;
        }

        // Losowanie z wagami (GDD 4.9). roll: liczba z [0, suma wag). Brak kandydatów: null.
        public static SettlementEventDefinition PickWeighted(IReadOnlyList<SettlementEventDefinition> candidates, int roll, bool late = false,
            StartingSituationDefinition situation = null)
        {
            foreach (SettlementEventDefinition candidate in candidates)
            {
                int weight = Weight(candidate, late, situation);
                if (roll < weight)
                    return candidate;
                roll -= weight;
            }
            return null;
        }

        public static int TotalWeight(IReadOnlyList<SettlementEventDefinition> candidates, bool late = false,
            StartingSituationDefinition situation = null)
        {
            int total = 0;
            foreach (SettlementEventDefinition candidate in candidates)
                total += Weight(candidate, late, situation);
            return total;
        }

        // Czy dziś ktoś odpowiada na wydarzenie (leży kość na czynności, która je łagodzi). Prognoza zakłada, że plan się powtarza.
        public static bool IsCountered(GameState state, SettlementEventDefinition definition)
        {
            return definition.CounterActionId != null && state.Assignments.DiceOn(definition.CounterActionId) > 0;
        }

        // Odpowiedź albo ulepszenie osady znosi skutek nocny i większe zużycie wody.
        public static bool IsNeutralized(GameState state, SettlementEventDefinition definition)
        {
            return IsCountered(state, definition) || SettlementUpgradeRules.IsImmune(state, definition.Id);
        }

        // Wydarzenia warunkowe, których warunek jest teraz spełniony (wskaźnik ryzyka na pasku, GDD 4.9).
        public static List<SettlementEventDefinition> Risks(GameState state)
        {
            var result = new List<SettlementEventDefinition>();
            foreach (SettlementEventDefinition definition in state.Content.Events)
            {
                if (definition.Condition != EventCondition.None && IsConditionMet(state, definition)
                    && !SettlementUpgradeRules.IsImmune(state, definition.Id))
                    result.Add(definition);
            }
            return result;
        }
    }
}
