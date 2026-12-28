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
                return state.WorkshopOrder != null || state.Parts.Total > 0 || state.Schematics.Exists(known => known.Kind == SchematicKind.Part);
            if (action.Kind == ActionKind.Talk)
                return TalkRules.IsAvailable(state);
            if (action.Kind == ActionKind.Build)
                return state.Construction != null;
            if (action.AvailableDuringEventId == null)
                return true;
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.Id == action.AvailableDuringEventId)
                    return true;
            }
            return false;
        }

        // Ile kości dziennie przyjmie czynność: opieka po CareDicePerPatient na każdego rannego w osadzie, budowa tyle, ile brakuje.
        public static int DiceLimit(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Care)
                return CareRules.Patients(state).Count * state.Config.CareDicePerPatient;
            if (action.Kind == ActionKind.Build)
                return SettlementUpgradeRules.DiceLeft(state);
            return action.DiceLimitPerDay;
        }

        // Ile surowca pochłoną dziś wieczorem wszystkie przydzielone czynności (withWorkshop: razem z przepisem w Warsztacie).
        public static int CostToday(GameState state, ResourceType resource, bool withWorkshop = true)
        {
            int total = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.CostResource == resource)
                    total += state.Assignments.DiceOn(action.Id) * action.CostPerDie;
            }
            if (withWorkshop && WorkshopRules.Crafter(state) != null)
                total += WorkshopRules.Cost(state, state.WorkshopOrder, resource);
            return total;
        }

        // Czy starczy surowca na jeszcze jedną kość tej czynności (wliczając już przydzielone).
        public static bool CanAffordOneMore(GameState state, ActionDefinition action)
        {
            if (action.Kind == ActionKind.Workshop)
                return state.WorkshopOrder != null && WorkshopRules.HasMaterial(state, state.WorkshopOrder);
            if (action.CostPerDie == 0)
                return true;
            int stock = state.Storehouse.Get(action.CostResource).CurrentAmount;
            return CostToday(state, action.CostResource) + action.CostPerDie <= stock;
        }
    }
}
