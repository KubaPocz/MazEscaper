namespace Core
{
    /// <summary>
    /// Rola: koniec wieczoru dla całej rozgrywki (GDD 1.6, 6.4). Ucieczkę ustawia już ExpeditionSystem;
    /// tu: wszyscy martwi = porażka, a dzień ubywa z licznika zamykania (zero = labirynt zamknięty, porażka).
    /// Zmienia: GameState.ClosingDaysLeft, Outcome, EventLog.
    /// Używane przez: EveningPhaseSystem na samym końcu wieczoru.
    /// </summary>
    public static class GameEndSystem
    {
        public static void Evening(GameState state)
        {
            if (state.IsOver)
                return;
            if (state.Residents.Count == 0)
            {
                state.Outcome = GameOutcome.AllDead;
                state.EventLog.Add(state.CurrentDay, state.Phase, "Nikt nie przezyl. Osada przestala istniec.");
                return;
            }

            state.ClosingDaysLeft--;
            if (state.ClosingDaysLeft > 0)
                return;
            state.Outcome = GameOutcome.LabyrinthClosed;
            state.EventLog.Add(state.CurrentDay, state.Phase, "Labirynt sie zamknal. Nie ma juz drogi wyjscia.");
        }
    }
}
