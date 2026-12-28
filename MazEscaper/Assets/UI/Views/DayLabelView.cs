using Core;

namespace UI
{
    /// <summary>
    /// Rola: nagłówek górnego paska: dzień z ilu, a pod nim faza, ile dni do zamknięcia labiryntu
    /// (czerwone na ostatnie dni) i postęp elementów wyjścia.
    /// </summary>
    public class DayLabelView:LabelView
    {
        private const int ClosingWarningDays = 5;

        public override void Render(GameState state)
        {
            // Dwie linie jak na planszy: "Dzien 9 z 28", pod spodem faza, zamknięcie labiryntu i elementy wyjścia.
            string days = state.ClosingDaysLeft == 1 ? "1 dzien" : $"{state.ClosingDaysLeft} dni";
            if (state.ClosingDaysLeft <= ClosingWarningDays)
                days = UiText.Colored(UiColors.DangerHex, days);
            string exit = EscapeRules.IsExitOpen(state)
                ? " · wyjscie otwarte"
                : $" · element {state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}";
            // Zapowiedź zamknięcia przejścia ważniejsza niż reszta linii; obie naraz nie mieszczą się w nagłówku.
            string closing = UiMapText.ClosingNote(state);
            string note = closing.Length > 0 ? UiText.Colored(UiColors.WarningHex, closing) : $"zamkniecie za {days}{exit}";
            text.text = $"<b>Dzien {state.CurrentDay} z {SituationRules.ClosingDays(state)}</b>\n"
                + UiStyle.Secondary($"{UiText.PhaseName(state.Phase)} · {note}");
        }
    }
}