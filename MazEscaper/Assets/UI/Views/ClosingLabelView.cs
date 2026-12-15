using Core;

namespace UI
{
    /// <summary>
    /// Rola: pasek informacji (GDD 10.3): dni do zamknięcia labiryntu i zebrane elementy ucieczki.
    /// Ostatnie dni na czerwono (zagrożenie porażką).
    /// </summary>
    public class ClosingLabelView : LabelView
    {
        private const int WarningDays = 5;

        public override void Render(GameState state)
        {
            string days = state.ClosingDaysLeft == 1 ? "1 dzien" : $"{state.ClosingDaysLeft} dni";
            if (state.ClosingDaysLeft <= WarningDays)
                days = UiText.Colored(UiColors.DangerHex, days);
            string exit = EscapeRules.IsExitOpen(state) ? "  " + UiStyle.Caption("Wyjscie otwarte") : "";
            text.text = $"{UiStyle.Caption("Zamkniecie za")} <b>{days}</b>   "
                + $"{UiStyle.Caption("Element")} <b>{state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}</b>{exit}";
        }
    }
}
