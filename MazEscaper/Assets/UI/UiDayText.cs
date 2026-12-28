using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty o upływie czasu: ile dni zostało do zamknięcia labiryntu i co mówi o tym podpowiedź.
    /// Zmienia: nic. Używane przez: DayBoxView, MainMenuView, PauseView.
    /// </summary>
    public static class UiDayText
    {
        private const int ClosingWarningDays = 5;

        // "zostalo 21 dni"; na ostatnie dni czerwone.
        public static string Left(GameState state)
        {
            string text = PlainLeft(state.ClosingDaysLeft);
            return state.ClosingDaysLeft <= ClosingWarningDays ? UiText.Colored(UiColors.DangerHex, text) : text;
        }

        // "Dzień 12, zostało 16 dni": menu i pauza, bez koloru, bo tam nic nie grozi.
        public static string Progress(GameState state)
        {
            return $"Dzień {state.CurrentDay}, {PlainLeft(state.ClosingDaysLeft)}";
        }

        private static string PlainLeft(int days)
        {
            return days == 1 ? "został 1 dzień" : days >= 2 && days <= 4 ? $"zostały {days} dni" : $"zostało {days} dni";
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
