namespace Core
{
    /// <summary>
    /// Rola: jedyne miejsce, które zmienia złoża przy osadzie (GDD 4.6).
    /// Evening: praca wydobywa tyle, ile dała z pełną wydajnością. SectorMapped: zmapowany sektor z tym surowcem odsłania nowe złoże.
    /// Zmienia: GameState.Deposits, EventLog. Używane przez: EveningPhaseSystem, ExpeditionSystem.
    /// </summary>
    public static class DepositSystem
    {
        public static void Evening(GameState state)
        {
            foreach (PositionDefinition position in state.Content.Positions)
            {
                int? left = state.Deposits.Left(position.Id);
                if (left.HasValue)
                    state.Deposits.Set(position.Id, left.Value - ProductionRules.Station(state, position.Id).FromDeposit);
            }
        }

        public static void SectorMapped(GameState state, Sector sector)
        {
            foreach (PositionDefinition position in state.Content.Positions)
            {
                int? left = state.Deposits.Left(position.Id);
                if (!left.HasValue || position.Resource != sector.LootResource || sector.LootRemaining <= 0)
                    continue;
                state.Deposits.Set(position.Id, left.Value + state.Config.DepositPerSector);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{position.Name}: zloze wieksze o {state.Config.DepositPerSector}.");
            }
        }
    }
}
