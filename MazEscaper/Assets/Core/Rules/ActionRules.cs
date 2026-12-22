namespace Core
{
    /// <summary>
    /// Rola: czyste reguły czynności pomocniczych (ActionDefinition, np. Ognisko):
    /// dostępność dziś (wydarzenie, w którym ma sens) i koszt w surowcach przydzielonych kości.
    /// Zmienia: nic.
    /// </summary>
    public static class ActionRules
    {
        public static bool IsAvailable(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Care)
                return CareRules.Patients(state).Count > 0;
            if (action.Kind == ActionKind.Workshop)
                return state.Content.Equipment.Count > 0 && state.Storehouse.Get(action.CostResource).CurrentAmount >= action.CostPerDie;
            if (action.Kind == ActionKind.Talk)
                return TalkRules.IsAvailable(state);
            if (action.AvailableDuringEventId == null)
                return true;
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.Id == action.AvailableDuringEventId)
                    return true;
            }
            return false;
        }

        // Ile kości dziennie przyjmie czynność: opieka po CareDicePerPatient na każdego rannego w osadzie.
        public static int DiceLimit(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Care)
                return CareRules.Patients(state).Count * state.Config.CareDicePerPatient;
            return action.DiceLimitPerDay;
        }

        // Ile surowca pochłoną dziś wieczorem wszystkie przydzielone czynności.
        public static int CostToday(GameState state, ResourceType resource)
        {
            int total = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.CostResource == resource)
                    total += state.Assignments.DiceOn(action.Id) * action.CostPerDie;
            }
            return total;
        }

        // Czy starczy surowca na jeszcze jedną kość tej czynności (wliczając już przydzielone).
        public static bool CanAffordOneMore(GameState state, ActionDefinition action)
        {
            if (action.CostPerDie == 0)
                return true;
            int stock = state.Storehouse.Get(action.CostResource).CurrentAmount;
            return CostToday(state, action.CostResource) + action.CostPerDie <= stock;
        }
    }
}
