namespace Core
{
    /// <summary>
    /// Rola: czy można przejść do następnej fazy. Dzień nie kończy się, dopóki ekipa w labiryncie czeka
    /// na decyzję gracza (zdarzenie wyprawy rozstrzyga się w trakcie dnia, GDD 7.1), a gra nie rusza bez wybranego kompletu części (4.10).
    /// Używane przez: AdvancePhaseCommand, UI (przycisk następnej fazy).
    /// </summary>
    public static class PhaseRules
    {
        public static PhaseBlockReason BlockReason(GameState state)
        {
            if (state.IsOver)
                return PhaseBlockReason.GameOver;
            if (state.StartingKits.Count > 0)
                return PhaseBlockReason.StartingKitNotChosen;
            if (state.Phase != Phase.Evening && ExpeditionEventRules.PendingDecision(state) != null)
                return PhaseBlockReason.ExpeditionDecisionPending;
            return PhaseBlockReason.None;
        }

        public static bool CanAdvance(GameState state)
        {
            return BlockReason(state) == PhaseBlockReason.None;
        }
    }
}
