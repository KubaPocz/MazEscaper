using System;

namespace Core
{
    /// <summary>
    /// Rola: reguły ulepszeń osady (GDD 4.2): co już stoi i co daje, czy można zacząć budowę i ile kości jeszcze trzeba.
    /// Każde ulepszenie raz, jedna budowa naraz; zapłatę zmniejsza to, co dziś wieczorem zużyją czynności i Warsztat.
    /// Zmienia: nic. Używane przez: ProductionRules, StressRules, ActionRules, StartConstructionCommand, widoki, boty.
    /// </summary>
    public static class SettlementUpgradeRules
    {
        public static bool IsBuilt(GameState state, string upgradeId)
        {
            return state.SettlementUpgrades.Contains(upgradeId);
        }

        // O ile więcej daje każdy próg na tym stanowisku.
        public static int ThresholdBonus(GameState state, string positionId)
        {
            int bonus = 0;
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (upgrade.PositionId == positionId && IsBuilt(state, upgrade.Id))
                    bonus += upgrade.ThresholdBonus;
            }
            return bonus;
        }

        // Ile stresu zdejmuje dzień wolny w tej osadzie.
        public static int DayOffRelief(GameState state)
        {
            int relief = state.Config.StressReliefDayOff;
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (IsBuilt(state, upgrade.Id))
                    relief += upgrade.RestStressRelief;
            }
            return relief;
        }

        public static SettlementUpgradeDefinition InProgress(GameState state)
        {
            return state.Construction != null ? state.Content.FindSettlementUpgrade(state.Construction.UpgradeId) : null;
        }

        // Ile kości przyjmie dziś budowa (0 = nic się nie buduje).
        public static int DiceLeft(GameState state)
        {
            return state.Construction == null ? 0 : Math.Max(0, state.Config.ConstructionDice - state.Construction.DiceDone);
        }

        // Kości pracy razem z położonymi w dzisiejszym planie. Wieczorem plan jest już wliczony w DiceDone.
        public static int DiceWithToday(GameState state)
        {
            if (state.Construction == null)
                return 0;
            return state.Construction.DiceDone + (state.Phase == Phase.Day ? DiceToday(state) : 0);
        }

        public static int DiceToday(GameState state)
        {
            int dice = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Build)
                    dice += state.Assignments.DiceOn(action.Id);
            }
            return dice;
        }

        public static ConstructionBlockReason BlockReason(GameState state, string upgradeId)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(upgradeId);
            if (upgrade == null)
                return ConstructionBlockReason.UnknownUpgrade;
            if (IsBuilt(state, upgradeId))
                return ConstructionBlockReason.AlreadyBuilt;
            if (state.Construction != null)
                return state.Construction.UpgradeId == upgradeId ? ConstructionBlockReason.InProgress : ConstructionBlockReason.OtherInProgress;
            if (state.Phase != Phase.Day)
                return ConstructionBlockReason.NotDayPhase;
            return Missing(state, upgrade, ResourceType.Wood) > 0 || Missing(state, upgrade, ResourceType.Stone) > 0
                ? ConstructionBlockReason.NotEnoughResources
                : ConstructionBlockReason.None;
        }

        // Ile surowca brakuje na budowę ponad to, co i tak pójdzie dziś na czynności i Warsztat.
        public static int Missing(GameState state, SettlementUpgradeDefinition upgrade, ResourceType resource)
        {
            int cost = upgrade.Cost(resource);
            if (cost == 0)
                return 0;
            return Math.Max(0, cost + ActionRules.CostToday(state, resource) - state.Storehouse.Get(resource).CurrentAmount);
        }
    }
}
