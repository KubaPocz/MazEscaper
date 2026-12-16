using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: przebieg wydarzeń w osadzie (GDD 4.9).
    /// Rano (Morning): zapowiedziane na dziś zaczyna się na pewno; inaczej rzut DailyEventChance i losowanie z wagami
    /// spośród dozwolonych (SettlementEventRules.Candidates). Pogoda wylosowana rano jest zapowiedzią na jutro,
    /// reszta zaczyna się od razu (skutki startowe: utrata żywności, statusy).
    /// Wieczorem (Evening, po upływie czasu statusów): skutki nocne trwających wydarzeń, chyba że zneutralizowane.
    /// Najwyżej jedno nowe wydarzenie dziennie.
    /// Zmienia: GameState.SettlementEvents, Storehouse (żywność), statusy mieszkańców, EventLog.
    /// </summary>
    public static class SettlementEventSystem
    {
        public static void Morning(GameState state)
        {
            Prune(state);

            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                if (settlementEvent.StartDay == state.CurrentDay)
                {
                    Begin(state, settlementEvent);
                    return; // zapowiedziane zajmuje wydarzenie tego dnia
                }
            }

            if (!state.Random.Chance(state.Config.DailyEventChance))
                return;

            List<SettlementEventDefinition> candidates = SettlementEventRules.Candidates(state);
            int totalWeight = SettlementEventRules.TotalWeight(candidates);
            if (totalWeight == 0)
                return;
            SettlementEventDefinition picked = SettlementEventRules.PickWeighted(candidates, state.Random.NextInt(0, totalWeight));
            Schedule(state, picked);
        }

        // Dodaje wydarzenie w czasie: zapowiedź na jutro albo start od razu. Publiczne dla testów i przyszłych scenariuszy.
        public static SettlementEvent Schedule(GameState state, SettlementEventDefinition definition)
        {
            int duration = state.Random.NextInt(definition.DurationDays, definition.DurationMaxDays + 1);
            var settlementEvent = new SettlementEvent(definition, SettlementEventRules.StartDayFor(state, definition), duration);
            state.SettlementEvents.Add(settlementEvent);

            if (settlementEvent.StartDay > state.CurrentDay)
                state.EventLog.Add(state.CurrentDay, state.Phase, $"Zapowiedz na jutro: {definition.Name} ({DaysText(duration)}).");
            else
                Begin(state, settlementEvent);
            return settlementEvent;
        }

        public static void Evening(GameState state)
        {
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                SettlementEventDefinition definition = settlementEvent.Definition;
                if (definition.NightStatusId == null)
                    continue;
                if (SettlementEventRules.IsCountered(state, definition))
                {
                    state.EventLog.Add(state.CurrentDay, state.Phase, $"{definition.Name}: osada ochroniona ({CounterName(state, definition)}).");
                    continue;
                }

                StatusDefinition status = state.Content.FindStatus(definition.NightStatusId);
                if (status == null)
                    continue;
                float chance = definition.NightStatusChancePercent / 100f;
                foreach (Resident resident in ExpeditionRules.AtHome(state))
                {
                    if (state.Random.Chance(chance))
                        StatusSystem.Grant(state, resident, status, true);
                }
            }
        }

        private static void Begin(GameState state, SettlementEvent settlementEvent)
        {
            SettlementEventDefinition definition = settlementEvent.Definition;
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Wydarzenie: {definition.Name} ({DaysText(settlementEvent.DurationDays)}).");

            if (definition.FoodLossPercent > 0)
            {
                ResourceStore food = state.Storehouse.Food;
                int lost = food.CurrentAmount * definition.FoodLossPercent / 100;
                food.RemoveResource(lost);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{definition.Name}: stracono {lost} zywnosci.");
            }

            StatusDefinition startStatus = definition.StartStatusId != null ? state.Content.FindStatus(definition.StartStatusId) : null;
            if (startStatus != null && definition.StartStatusPaired)
                GrantToRandomPair(state, startStatus);
            else if (startStatus != null)
                GrantToRandomResidents(state, startStatus, definition.StartStatusCount);
        }

        // Status dla count losowych mieszkańców spośród tych, którzy mogą go dostać.
        private static void GrantToRandomResidents(GameState state, StatusDefinition status, int count)
        {
            var candidates = new List<Resident>();
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (StatusRules.CanReceive(state, resident, status, true))
                    candidates.Add(resident);
            }
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                int index = state.Random.NextInt(0, candidates.Count);
                StatusSystem.Grant(state, candidates[index], status, true);
                candidates.RemoveAt(index);
            }
        }

        // Status dla dwóch losowych mieszkańców, każdy wskazuje drugiego (Konflikt). Gdy dwóch nie może go dostać: nic.
        private static void GrantToRandomPair(GameState state, StatusDefinition status)
        {
            var candidates = new List<Resident>();
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (StatusRules.CanReceive(state, resident, status, false))
                    candidates.Add(resident);
            }
            if (candidates.Count < 2)
                return;
            Resident first = candidates[state.Random.NextInt(0, candidates.Count)];
            candidates.Remove(first);
            Resident second = candidates[state.Random.NextInt(0, candidates.Count)];
            StatusSystem.Grant(state, first, status, false, second.Id.ToString());
            StatusSystem.Grant(state, second, status, false, first.Id.ToString());
        }

        // Usuwa wydarzenia zakończone przed wczoraj (wczorajsze zostają do reguły "nie dzień po dniu").
        private static void Prune(GameState state)
        {
            state.SettlementEvents.RemoveAll(e => e.LastDay < state.CurrentDay - 1);
        }

        private static string CounterName(GameState state, SettlementEventDefinition definition)
        {
            ActionDefinition action = state.Content.FindAction(definition.CounterActionId);
            return action != null ? action.Name : definition.CounterActionId;
        }

        private static string DaysText(int days)
        {
            return days == 1 ? "1 dzien" : $"{days} dni";
        }
    }
}
