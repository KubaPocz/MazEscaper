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

        // Zwraca, o ile urosło złoże.
        public static int SectorMapped(GameState state, Sector sector)
        {
            int total = 0;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                int gain = DepositRules.GainFrom(state, position, sector);
                if (gain == 0)
                    continue;
                state.Deposits.Set(position.Id, (state.Deposits.Left(position.Id) ?? 0) + gain);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{position.Name}: złoże większe o {gain} (zmapowana strefa {sector.Label}).");
                total += gain;
            }
            return total;
        }
    }
}
