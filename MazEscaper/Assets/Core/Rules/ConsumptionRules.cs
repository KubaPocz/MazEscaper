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
            return SumNeeded(state, ResourceType.Food, dayOffset);
        }

        public static int NeededWater(GameState state, int dayOffset = 0)
        {
            return SumNeeded(state, ResourceType.Water, dayOffset);
        }

        // Dawka osoby w danym dniu: cecha i wydarzenia (np. Susza +50% wody) razem, wynik w dół.
        public static int Need(GameState state, Resident resident, ResourceType resource, int dayOffset = 0)
        {
            int perResident = resource == ResourceType.Food ? state.Config.FoodPerResidentPerDay : state.Config.WaterPerResidentPerDay;
            int percent = SettlementEventRules.ConsumptionPercent(state, resource, dayOffset);
            foreach (TraitDefinition trait in resident.Traits)
                percent += trait.ConsumptionPercent;
            return Math.Max(0, perResident * (100 + percent) / 100);
        }

        private static int SumNeeded(GameState state, ResourceType resource, int dayOffset)
        {
            int total = 0;
            // Ekipa na wyprawie je własne zapasy (GDD 3.4), nie z magazynu.
            foreach (Resident resident in ExpeditionRules.AtHome(state, dayOffset))
                total += Need(state, resident, resource, dayOffset);
            return total;
        }

        // Ile żywności się psuje z zapasu PO zużyciu (w dół; poniżej FoodSpoilageMinStock nic, GDD 4.7).
        public static int SpoiledFood(int foodAfterUse, GameConfig config)
        {
            if (foodAfterUse <= 0 || foodAfterUse < config.FoodSpoilageMinStock)
                return 0;
            return (int)Math.Floor(foodAfterUse * (double)config.FoodSpoilageRate + 0.000001);
        }

        // Zapas po dodaniu produkcji, przycięty do pojemności (nadwyżka przepada).
        public static int StockAfterProduction(int current, int produced, int capacity)
        {
            return Math.Min(capacity, current + produced);
        }

        // Zapas żywności po jednym dniu: produkcja, potem zużycie, potem psucie reszty.
        public static int FoodAfterDay(int current, int produced, int needed, int capacity, GameConfig config)
        {
            int afterProduction = StockAfterProduction(current, produced, capacity);
            int used = Math.Min(needed, afterProduction);
            int remaining = afterProduction - used;
            return remaining - SpoiledFood(remaining, config);
        }

        // Zapas wody po jednym dniu: produkcja, potem zużycie (woda się nie psuje).
        public static int WaterAfterDay(int current, int produced, int needed, int capacity)
        {
            int afterProduction = StockAfterProduction(current, produced, capacity);
            return afterProduction - Math.Min(needed, afterProduction);
        }
    }
}