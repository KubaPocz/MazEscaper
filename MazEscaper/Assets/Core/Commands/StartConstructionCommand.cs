using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz zaczyna budowę ulepszenia osady (GDD 4.2): surowce schodzą od razu, a w tabeli dnia pojawia się kolumna Budowa.
    /// Widok sprawdza wcześniej SettlementUpgradeRules.BlockReason; niedozwolone wykonanie to błąd programisty.
    /// Cofnięcie (tego samego dnia) oddaje surowce. Kości położone na budowie historia cofa wcześniej.
    /// </summary>
    public class StartConstructionCommand : IUndoableCommand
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
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(upgradeId);
            state.Storehouse.Wood.RemoveResource(upgrade.WoodCost);
            state.Storehouse.Stone.RemoveResource(upgrade.StoneCost);
            state.Construction = new Construction(upgradeId);
        }

        public void Undo(GameState state)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(upgradeId);
            state.Storehouse.Wood.AddResource(upgrade.WoodCost);
            state.Storehouse.Stone.AddResource(upgrade.StoneCost);
            state.Construction = null;
        }
    }
}
