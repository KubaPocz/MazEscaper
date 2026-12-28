using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz zaczyna budowę ulepszenia osady (GDD 4.2): surowce schodzą od razu, a w tabeli dnia pojawia się kolumna Budowa.
    /// Widok sprawdza wcześniej SettlementUpgradeRules.BlockReason; niedozwolone wykonanie to błąd programisty.
    /// Dopóki nikt nie pracował przy poprzedniej budowie, nowa ją zastępuje, a surowce z tamtej wracają; kości na Budowie zostają.
    /// </summary>
    public class StartConstructionCommand : ICommand
    {
        private readonly string upgradeId;

        public StartConstructionCommand(string upgradeId)
        {
            this.upgradeId = upgradeId ?? throw new ArgumentNullException(nameof(upgradeId));
        }

        public void Execute(GameState state)
        {
            ConstructionBlockReason reason = SettlementUpgradeRules.BlockReason(state, upgradeId);
            if (reason != ConstructionBlockReason.None)
                throw new InvalidOperationException($"Nie mozna zaczac budowy '{upgradeId}': {reason}.");
            if (state.Construction != null)
                CancelConstructionCommand.Refund(state);
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(upgradeId);
            state.Storehouse.Wood.RemoveResource(SettlementUpgradeRules.Cost(state, upgrade, ResourceType.Wood));
            state.Storehouse.Stone.RemoveResource(SettlementUpgradeRules.Cost(state, upgrade, ResourceType.Stone));
            state.Construction = new Construction(upgradeId);
        }
    }
}
