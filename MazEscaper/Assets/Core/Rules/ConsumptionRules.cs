using System;

namespace Core
{
    /// <summary>
    /// Rola: reguły zużycia i psucia oraz "zapas po jednym dniu" (używane przez wieczór i prognozę).
    /// Zmienia: nic (same czyste funkcje).
    /// </summary>
    public static class ConsumptionRules
    {
        public static int NeededFood(GameState state, int dayOffset = 0)
        {
            return FoodNeeded(state, PortionRules.On(state, dayOffset), dayOffset);
        }

        // Ile żywności zje osada przy tej porcji.
        public static int FoodNeeded(GameState state, FoodPortion portion, int dayOffset = 0)
        {
            int total = 0;
            foreach (Resident resident in ExpeditionRules.AtHome(state, dayOffset))
                total += FoodNeed(state.Config, resident, portion);
            return total;
        }

        public static int NeededWater(GameState state, int dayOffset = 0)
        {
            int total = 0;
            // Ekipa na wyprawie pije własne zapasy (GDD 3.4), nie z magazynu.
            foreach (Resident resident in ExpeditionRules.AtHome(state, dayOffset))
                total += WaterNeed(state, resident, dayOffset);
            return total;
        }

        // Dawka osoby w danym dniu: żywność wg porcji, woda wg wydarzeń (Susza +50%), obie mniejsze u Skromnego.
        public static int Need(GameState state, Resident resident, ResourceType resource, int dayOffset = 0)
        {
            return resource == ResourceType.Food
                ? FoodNeed(state.Config, resident, PortionRules.On(state, dayOffset))
                : WaterNeed(state, resident, dayOffset);
        }

        private static int FoodNeed(GameConfig config, Resident resident, FoodPortion portion)
        {
            return Math.Max(0, PortionRules.FoodPerResident(config, portion) - Reduction(resident));
        }

        private static int WaterNeed(GameState state, Resident resident, int dayOffset)
        {
            int percent = 100 + SettlementEventRules.ConsumptionPercent(state, ResourceType.Water, dayOffset);
            return Math.Max(0, state.Config.WaterPerResidentPerDay * percent / 100 - Reduction(resident));
        }

        private static int Reduction(Resident resident)
        {
            int reduction = 0;
            foreach (TraitDefinition trait in resident.Traits)
                reduction += trait.ConsumptionReduction;
            return reduction;
        }

        // Ile żywności się psuje z zapasu PO zużyciu (w dół; poniżej FoodSpoilageMinStock nic, GDD 4.7).
        // ratePercent: jaka część zwykłego psucia (Spichlerz: 50).
        public static int SpoiledFood(int foodAfterUse, GameConfig config, int ratePercent = 100)
        {
            if (foodAfterUse <= 0 || foodAfterUse < config.FoodSpoilageMinStock)
                return 0;
            return (int)Math.Floor(foodAfterUse * (double)config.FoodSpoilageRate * ratePercent / 100 + 0.000001);
        }

        // Zapas po dodaniu produkcji, przycięty do pojemności (nadwyżka przepada).
        public static int StockAfterProduction(int current, int produced, int capacity)
        {
            return Math.Min(capacity, current + produced);
        }

        // Zapas żywności po jednym dniu: produkcja, zużycie, strata z wydarzenia (Szczury), na końcu psucie reszty.
        public static int FoodAfterDay(int current, int produced, int needed, int capacity, GameConfig config,
            int lossPercent = 0, int spoilagePercent = 100)
        {
            int afterProduction = StockAfterProduction(current, produced, capacity);
            int remaining = afterProduction - Math.Min(needed, afterProduction);
            remaining -= remaining * lossPercent / 100;
            return remaining - SpoiledFood(remaining, config, spoilagePercent);
        }

        // Zapas wody po jednym dniu: produkcja, potem zużycie (woda się nie psuje).
        public static int WaterAfterDay(int current, int produced, int needed, int capacity)
        {
            int afterProduction = StockAfterProduction(current, produced, capacity);
            return afterProduction - Math.Min(needed, afterProduction);
        }
    }
}
