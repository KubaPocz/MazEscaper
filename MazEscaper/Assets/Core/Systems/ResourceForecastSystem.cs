using System;

namespace Core
{
    /// <summary>
    /// Rola: prognoza żywności i wody (jutro, bilans, dni do wyczerpania, poziom).
    /// Zakłada, że obecny plan dnia (przydział punktów) powtarza się w kolejnych dniach.
    /// Zmienia: nic (czysta, liczy tymi samymi funkcjami co wieczór).
    /// </summary>
    public static class ResourceForecastSystem
    {
        public static ResourceForecast ForecastFood(GameState state)
        {
            int capacity = state.Storehouse.Food.Capacity;
            return Forecast(state, state.Storehouse.Food.CurrentAmount,
                (amount, day) => ConsumptionRules.FoodAfterDay(amount, ProductionRules.Produced(state, ResourceType.Food, day),
                    ConsumptionRules.NeededFood(state, day), capacity, state.Config,
                    SettlementEventRules.FoodLossPercent(state, day), SettlementUpgradeRules.SpoilagePercent(state)));
        }

        public static ResourceForecast ForecastWater(GameState state)
        {
            int capacity = state.Storehouse.Water.Capacity;
            return Forecast(state, state.Storehouse.Water.CurrentAmount,
                (amount, day) => ConsumptionRules.WaterAfterDay(amount, ProductionRules.Produced(state, ResourceType.Water, day),
                    ConsumptionRules.NeededWater(state, day), capacity));
        }

        // Drewno i kamień: o ile zmieni się zapas dziś wieczorem (produkcja bez nadwyżki minus czynności, Warsztat i materiał stanowisk).
        // Nie mają stałego zużycia, więc nie ma dla nich prognozy na dni. Wieczorem dzień jest już rozliczony.
        public static int MaterialBalance(GameState state, ResourceType resource)
        {
            if (state.Phase == Phase.Evening)
                return 0;
            ResourceStore store = state.Storehouse.Get(resource);
            int after = ConsumptionRules.StockAfterProduction(store.CurrentAmount, ProductionRules.Produced(state, resource), store.Capacity);
            return after - ActionRules.CostToday(state, resource) - store.CurrentAmount;
        }

        // Wspólna część: nextDay to funkcja "(zapas, dzień od dziś) -> zapas po tym dniu" dla danego zasobu.
        // Dzień 0 to dzisiejszy wieczór; kolejne dni powtarzają dzisiejszy plan, ale z wydarzeniami
        // tych dni (trwająca i zapowiedziana pogoda, GDD 4.9).
        private static ResourceForecast Forecast(GameState state, int current, Func<int, int, int> nextDay)
        {
            GameConfig config = state.Config;

            // Wieczorem dzisiejszy dzień jest już rozliczony: prognoza zaczyna się od jutra.
            int first = state.Phase == Phase.Evening ? 1 : 0;
            Func<int, int, int> fromFirst = (amount, day) => nextDay(amount, day + first);

            int tomorrow = fromFirst(current, 0);
            int dailyBalance = tomorrow - current;
            int? daysToEmpty = DaysToEmpty(current, fromFirst, config.ForecastHorizonDays);
            ForecastLevel level = GetLevel(daysToEmpty, config);

            return new ResourceForecast(tomorrow, dailyBalance, daysToEmpty, level);
        }

        // Liczba dni do zera (0..horizon) albo null, gdy zapas starcza dłużej niż horyzont.
        private static int? DaysToEmpty(int current, Func<int, int, int> nextDay, int horizon)
        {
            // Zapas pusty dziś i pusty jutro: wyczerpany już teraz.
            if (current <= 0 && nextDay(current, 0) <= 0)
                return 0;

            for (int day = 1; day <= horizon; day++)
            {
                current = nextDay(current, day - 1);
                if (current <= 0)
                    return day;
            }

            return null;
        }

        private static ForecastLevel GetLevel(int? daysToEmpty, GameConfig config)
        {
            if (daysToEmpty == null)
                return ForecastLevel.Green;
            if (daysToEmpty > config.ForecastYellowDays)
                return ForecastLevel.Green;
            if (daysToEmpty > config.ForecastRedDays)
                return ForecastLevel.Yellow;
            return ForecastLevel.Red;
        }
    }
}