namespace Core
{
    /// <summary>
    /// Rola: przebieg dnia (GDD 3): dzień, w którym gracz rozdaje kości, i wieczór z rozliczeniem. Nowy dzień zaczyna się
    /// od razu od wydarzeń, wymarszu ekipy i rzutu, więc gracz nigdy nie stoi w fazie, w której nie ma co robić.
    /// Zmienia: GameState (faza, dzień i wszystko, co zmieniają wołane systemy). Używane przez: AdvancePhaseCommand.
    /// </summary>
    public static class PhaseSystem
    {
        public static void NextPhase(GameState state)
        {
            if (state.Phase == Phase.Evening)
            {
                state.CurrentDay++;
                state.Phase = Phase.Day;
                StartDay(state);
            }
            else
            {
                state.Phase = Phase.Evening;
                EveningPhaseSystem.ApplyPhase(state);
            }
        }

        private static void StartDay(GameState state)
        {
            state.Assignments.Clear();
            RationRules.ClearReservations(state);
            state.Portion = FoodPortion.Normal;
            SettlementEventSystem.Morning(state);
            ExpeditionSystem.Morning(state);
            ConflictSystem.Morning(state);
            // Po wydarzeniach i wymarszu: statusy z poranka już działają, ekipa w drodze nie rzuca.
            DiceSystem.RollMorning(state);
        }
    }
}
