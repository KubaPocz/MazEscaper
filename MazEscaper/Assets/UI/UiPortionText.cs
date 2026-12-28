using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty wyboru porcji jedzenia: zmiana stresu, brak zapasu i dla ilu osób starczy.
    /// Zmienia: nic. Używane przez: PortionTileView, PortionBarView.
    /// </summary>
    public static class UiPortionText
    {
        public static string Details(GameState state, FoodPortion portion)
        {
            int needed = ConsumptionRules.FoodNeeded(state, portion);
            if (portion == FoodPortion.Lavish && !PortionRules.IsAffordable(state, portion))
                return UiText.Colored(UiColors.WarningHex, $"brakuje {needed - RationRules.AvailableFood(state)}");
            int stress = PortionRules.StressDelta(state.Config, portion);
            return stress == 0 ? "bez zmian" : $"stres {stress:+0;-0}%";
        }

        // Przy niedoborze: dla ilu osób starczy jedzenia i wody; pusty, gdy starczy dla wszystkich.
        public static string Shortage(GameState state)
        {
            if (!RationRules.IsShortage(state))
                return "";
            int count = ExpeditionRules.AtHome(state).Count;
            int food = count - RationRules.Unfed(state, RationRules.AvailableFood(state), ResourceType.Food).Count;
            int water = count - RationRules.Unfed(state, RationRules.AvailableWater(state), ResourceType.Water).Count;
            return $"{UiText.Colored(UiColors.DangerHex, "<b>Niedobor</b>")} jedzenie dla {food} z {count}, woda dla {water} z {count}. "
                + "Zaznacz \"Je\" przy osobach, ktore maja dostac pelna dawke.";
        }
    }
}
