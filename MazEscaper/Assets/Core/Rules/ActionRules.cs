namespace Core
{
    /// <summary>
    /// Rola: czyste reguły czynności pomocniczych (ActionDefinition, np. Ognisko):
    /// dostępność dziś (wydarzenie, w którym ma sens) i koszt w surowcach przydzielonych punktów.
    /// Zmienia: nic.
    /// </summary>
    public static class ActionRules
    {
        public static bool IsAvailable(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Care)
                return CareRules.Patients(state).Count > 0;
            if (action.AvailableDuringEventId == null)
                return true;
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.Id == action.AvailableDuringEventId)
                    return true;
            }
            return false;
        }

        // Ile punktów dziennie przyjmie czynność: opieka po CareCostPoints na każdego rannego w osadzie.
        public static int PointLimit(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Care)
                return CareRules.Patients(state).Count * state.Config.CareCostPoints;
            return action.PointLimitPerDay;
        }

        // Ile surowca pochłoną dziś wieczorem wszystkie przydzielone czynności.
        public static int CostToday(GameState state, ResourceType resource)
        {
            int total = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.CostResource == resource)
                    total += state.Assignments.PointsOn(action.Id) * action.CostPerPoint;
            }
            return total;
        }

        // Czy starczy surowca na jeszcze jeden punkt tej czynności (wliczając już przydzielone).
        public static bool CanAffordOneMore(GameState state, ActionDefinition action)
        {
            if (action.CostPerPoint == 0)
                return true;
            int stock = state.Storehouse.Get(action.CostResource).CurrentAmount;
            return CostToday(state, action.CostResource) + action.CostPerPoint <= stock;
        }
    }
}
