using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: poranna kłótnia z napięcia (ConflictRules): para dostaje Konflikt, każdy wskazuje drugiego (TargetId),
    /// więc nie staną do jednej pracy (StatusRules.ConflictPartnerOn).
    /// Zmienia: statusy pary, EventLog. Używane przez: PhaseSystem rano, po wymarszu wyprawy.
    /// </summary>
    public static class ConflictSystem
    {
        public static void Morning(GameState state)
        {
            IReadOnlyList<Resident> pair = ConflictRules.PairOn(state, state.CurrentDay);
            if (pair == null)
                return;
            StatusDefinition conflict = state.Content.FindStatus(StatusIds.Conflict);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{pair[0].Name} i {pair[1].Name} kloca sie z napiecia.");
            StatusSystem.Grant(state, pair[0], conflict, false, pair[1].Id.ToString());
            StatusSystem.Grant(state, pair[1], conflict, false, pair[0].Id.ToString());
        }
    }
}
