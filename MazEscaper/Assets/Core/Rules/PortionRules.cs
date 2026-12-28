namespace Core
{
    /// <summary>
    /// Rola: porcja żywności (GDD 4.5): ile jednostek na osobę, jak zmienia stres i kiedy naprawdę obowiązuje.
    /// Obfita wymaga żywności dla wszystkich w osadzie; gdy jej nie starcza, osada je zwykłą porcję, więc nikt nie głoduje przez hojność.
    /// Zmienia: nic. Używane przez: ConsumptionRules, StressRules, SetPortionCommand, widoki, bot.
    /// </summary>
    public static class PortionRules
    {
        public static int FoodPerResident(GameConfig config, FoodPortion portion)
        {
            switch (portion)
            {
                case FoodPortion.Modest: return config.ModestPortionFood;
                case FoodPortion.Lavish: return config.LavishPortionFood;
                default: return config.FoodPerResidentPerDay;
            }
        }

        // Zmiana stresu każdego, kto dostał tę porcję.
        public static int StressDelta(GameConfig config, FoodPortion portion)
        {
            switch (portion)
            {
                case FoodPortion.Modest: return config.StressFromModestPortion;
                case FoodPortion.Lavish: return -config.StressReliefLavishPortion;
                default: return 0;
            }
        }

        // Porcja, którą osada zje w danym dniu. Prognoza powtarza dzisiejszy wybór; wieczorem dzień jest już rozliczony,
        // a nowy zaczyna się od zwykłej porcji.
        public static FoodPortion On(GameState state, int dayOffset = 0)
        {
            if (state.Phase == Phase.Evening && dayOffset > 0)
                return FoodPortion.Normal;
            return state.Portion == FoodPortion.Lavish && !IsAffordable(state, FoodPortion.Lavish) ? FoodPortion.Normal : state.Portion;
        }

        // Czy zapasu po dzisiejszej produkcji starczy na tę porcję dla każdego w osadzie.
        public static bool IsAffordable(GameState state, FoodPortion portion)
        {
            return RationRules.AvailableFood(state) >= ConsumptionRules.FoodNeeded(state, portion);
        }

        public static bool CanChoose(GameState state, FoodPortion portion)
        {
            return state.Phase == Phase.Day && state.Portion != portion
                && (portion != FoodPortion.Lavish || IsAffordable(state, portion));
        }
    }
}
