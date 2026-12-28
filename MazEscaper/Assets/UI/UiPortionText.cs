using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty wyboru porcji jedzenia: koszt dla całej osady i zmiana stresu.
    /// Zmienia: nic. Używane przez: PortionTileView.
    /// </summary>
    public static class UiPortionText
    {
        public static string Details(GameState state, FoodPortion portion)
        {
            int needed = ConsumptionRules.FoodNeeded(state, portion);
            string cost = $"{needed} zywnosci";
            if (portion == FoodPortion.Lavish && !PortionRules.IsAffordable(state, portion))
                return $"{cost}\n{UiText.Colored(UiColors.WarningHex, $"brakuje {needed - RationRules.AvailableFood(state)}")}";
            int stress = PortionRules.StressDelta(state.Config, portion);
            return $"{cost}\n{(stress == 0 ? "bez zmian" : $"stres {stress:+0;-0}%")}";
        }
    }
}
