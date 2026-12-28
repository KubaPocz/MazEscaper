using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty o upływie czasu: ile dni zostało do zamknięcia labiryntu i co mówi o tym podpowiedź.
    /// Zmienia: nic. Używane przez: DayBoxView.
    /// </summary>
    public static class UiDayText
    {
        private const int ClosingWarningDays = 5;

        // "zostalo 21 dni"; na ostatnie dni czerwone.
        public static string Left(GameState state)
        {
            int days = state.ClosingDaysLeft;
            string text = days == 1 ? "został 1 dzień" : days >= 2 && days <= 4 ? $"zostały {days} dni" : $"zostało {days} dni";
            return days <= ClosingWarningDays ? UiText.Colored(UiColors.DangerHex, text) : text;
        }

        public static string Tooltip(GameState state)
        {
            string exit = EscapeRules.IsExitOpen(state) ? "Wyjście jest otwarte."
                : $"Elementy ucieczki: {state.EscapeElementsFound} z {state.Config.EscapeElementsRequired}.";
            string closing = UiMapText.ClosingNote(state);
            return $"Labirynt zamknie się po dniu {SituationRules.ClosingDays(state)}.\n{exit}"
                + (closing.Length > 0 ? "\n" + UiText.Colored(UiColors.WarningHex, UiText.Capitalized(closing) + ".") : "");
        }
    }
}
