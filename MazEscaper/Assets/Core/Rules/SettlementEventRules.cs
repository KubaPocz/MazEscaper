using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wydarzeń w osadzie (GDD 4.9):
    /// - które wydarzenia trwają w danym dniu i jakie dają modyfikatory produkcji i zużycia;
    /// - które mogą zostać wylosowane (warunek, bez dwóch negatywnych dzień po dniu, bez powtórki trwającego);
    /// - czy wydarzenie zostało dziś zneutralizowane czynnością (np. Ognisko na Mroźną noc);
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
                total += settlementEvent.Definition.ProductionPercent(resource);
            return total;
        }

        public static int ConsumptionPercent(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (SettlementEvent settlementEvent in ActiveOn(state, state.CurrentDay + dayOffset))
                total += settlementEvent.Definition.ConsumptionPercent(resource);
            return total;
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

        // Losowanie z wagami (GDD 4.9). roll: liczba z [0, suma wag). Brak kandydatów: null.
        public static SettlementEventDefinition PickWeighted(IReadOnlyList<SettlementEventDefinition> candidates, int roll)
        {
            foreach (SettlementEventDefinition candidate in candidates)
            {
                if (roll < candidate.Weight)
                    return candidate;
                roll -= candidate.Weight;
            }
            return null;
        }

        public static int TotalWeight(IReadOnlyList<SettlementEventDefinition> candidates)
        {
            int total = 0;
            foreach (SettlementEventDefinition candidate in candidates)
                total += candidate.Weight;
            return total;
        }

        // Czy dziś wykonano czynność, która neutralizuje nocne skutki wydarzenia.
        public static bool IsCountered(GameState state, SettlementEventDefinition definition)
        {
            return definition.CounterActionId != null && state.Assignments.PointsOn(definition.CounterActionId) > 0;
        }

        // Wydarzenia warunkowe, których warunek jest teraz spełniony (wskaźnik ryzyka na pasku, GDD 4.9).
        public static List<SettlementEventDefinition> Risks(GameState state)
        {
            var result = new List<SettlementEventDefinition>();
            foreach (SettlementEventDefinition definition in state.Content.Events)
            {
                if (definition.Condition != EventCondition.None && IsConditionMet(state, definition))
                    result.Add(definition);
            }
            return result;
        }
    }
}
