namespace Core
{
    /// <summary>
    /// Rola: co zmienia sytuacja startowa (GDD 4.11). Bez sytuacji (null) wszystko jest jak w configu.
    /// Zmienia: nic. Używane przez: GameState, ProductionRules, SettlementEventRules, SettlementUpgradeRules, widoki.
    /// </summary>
    public static class SituationRules
    {
        // Jaka część premii z progów zostaje na tym stanowisku.
        public static int ThresholdBonusPercent(GameState state, string positionId)
        {
            StartingSituationDefinition situation = state.Situation;
            return situation != null && situation.PositionId == positionId ? situation.ThresholdBonusPercent : 100;
        }

        public static int EventWeightPercent(StartingSituationDefinition situation, string eventId)
        {
            return situation != null && situation.FrequentEventId == eventId ? situation.EventWeightPercent : 100;
        }

        public static int UpgradeCostPercent(GameState state, string upgradeId)
        {
            StartingSituationDefinition situation = state.Situation;
            return situation != null && situation.CheaperUpgradeId == upgradeId ? situation.UpgradeCostPercent : 100;
        }

        public static int FoodWaterCapacity(GameConfig config, StartingSituationDefinition situation)
        {
            return situation != null && situation.FoodWaterCapacity > 0 ? situation.FoodWaterCapacity : config.FoodWaterStorageCapacity;
        }

        public static int StartingFood(GameConfig config, StartingSituationDefinition situation)
        {
            return situation != null && situation.StartingSupplies > 0 ? situation.StartingSupplies : config.StartingFood;
        }

        public static int StartingWater(GameConfig config, StartingSituationDefinition situation)
        {
            return situation != null && situation.StartingSupplies > 0 ? situation.StartingSupplies : config.StartingWater;
        }

        // Ile dni ma cała gra.
        public static int ClosingDays(GameConfig config, StartingSituationDefinition situation)
        {
            return config.ClosingCounterDays + (situation?.ClosingDaysChange ?? 0);
        }

        public static int ClosingDays(GameState state)
        {
            return ClosingDays(state.Config, state.Situation);
        }
    }
}
