namespace Core
{
    /// <summary>
    /// Rola: wieczorne wytwarzanie w warsztacie (prototyp 2.0, Etap 4): każda kość na Warsztacie to jedna sztuka
    /// wybranego przedmiotu. Części płaci EveningPhaseSystem jak koszt każdej czynności.
    /// Zmienia: GameState.Equipment, GameState.CraftedItemId (raport), EventLog. Używane przez: EveningPhaseSystem.
    /// </summary>
    public static class WorkshopSystem
    {
        public static void Evening(GameState state)
        {
            state.CraftedItemId = null;
            EquipmentDefinition item = EquipmentRules.WorkshopItem(state);
            if (item == null)
                return;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                int made = action.Kind == ActionKind.Workshop ? state.Assignments.DiceOn(action.Id) : 0;
                if (made <= 0)
                    continue;
                state.Equipment.Add(item.Id, made);
                state.CraftedItemId = item.Id;
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{action.Name}: gotowe wyposazenie: {item.Name}.");
            }
        }
    }
}
