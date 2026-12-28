using System;

namespace Core
{
    /// <summary>
    /// Rola: rezygnacja z budowy, przy której nikt jeszcze nie pracował (GDD 4.2): surowce wracają, a kości z Budowy są znowu wolne.
    /// Widok sprawdza wcześniej SettlementUpgradeRules.CanCancel; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class CancelConstructionCommand : ICommand
    {
        public void Execute(GameState state)
        {
            if (!SettlementUpgradeRules.CanCancel(state))
                throw new InvalidOperationException("Z tej budowy nie mozna zrezygnowac.");
            Refund(state);
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind != ActionKind.Build)
                    continue;
                foreach (Resident resident in state.Residents)
                {
                    foreach (int die in state.Assignments.DiceIndexes(resident.Id, action.Id))
                        state.Assignments.Remove(resident.Id, die);
                }
            }
            state.Construction = null;
        }

        // Oddaje surowce zapłacone za trwającą budowę.
        internal static void Refund(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            state.Storehouse.Wood.AddResource(SettlementUpgradeRules.Cost(state, upgrade, ResourceType.Wood));
            state.Storehouse.Stone.AddResource(SettlementUpgradeRules.Cost(state, upgrade, ResourceType.Stone));
        }
    }
}
