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
            text.text = $"<b>Dzien {state.CurrentDay} z {state.Config.ClosingCounterDays}</b>\n"
                + UiStyle.Secondary($"{UiText.PhaseName(state.Phase)} · labirynt zamknie sie za {days}{exit}");
        }
    }
}