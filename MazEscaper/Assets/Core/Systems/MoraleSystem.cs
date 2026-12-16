using System;

namespace Core
{
    /// <summary>
    /// Rola: morale osady z braków i spokoju (GDD 4.5, 5.9; jedno morale dla osady w prototypie).
    /// Wieczór, w którym ktoś w osadzie nie dostał jedzenia lub wody: -MoraleLossOnShortage.
    /// Spokojny wieczór (bez braków i bez śmierci) liczy się do odbudowy: co MoraleRecoveryCalmDays takich
    /// wieczorów z rzędu +1 (ROBOCZE: zastępuje Dobry nastrój i Ognisko, których prototyp jeszcze nie ma).
    /// Skutek: przy MoraleRefusesExpeditions nikt nie idzie na wyprawę (ExpeditionRules).
    /// Zmienia: GameState.Morale, MoraleCalmDays, EventLog. Używane przez: EveningPhaseSystem po racjach.
    /// </summary>
    public static class MoraleSystem
    {
        public static void Evening(GameState state, EveningReport report, bool someoneDied)
        {
            GameConfig config = state.Config;
            bool shortage = report.HungryResidentIds.Count > 0 || report.ThirstyResidentIds.Count > 0;
            if (shortage)
            {
                state.MoraleCalmDays = 0;
                Change(state, -config.MoraleLossOnShortage, "braki jedzenia lub wody");
                return;
            }
            if (someoneDied)
            {
                state.MoraleCalmDays = 0;
                return;
            }

            state.MoraleCalmDays++;
            if (state.MoraleCalmDays < config.MoraleRecoveryCalmDays || state.Morale >= config.MaxMorale)
                return;
            state.MoraleCalmDays = 0;
            Change(state, 1, $"{config.MoraleRecoveryCalmDays} spokojne dni");
        }

        private static void Change(GameState state, int delta, string reason)
        {
            GameConfig config = state.Config;
            int before = state.Morale;
            state.Morale = Math.Max(config.MinMorale, Math.Min(config.MaxMorale, state.Morale + delta));
            if (state.Morale == before)
                return;
            string warning = state.Morale <= config.MoraleRefusesExpeditions ? " Nikt nie chce isc do labiryntu." : "";
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Morale {before} -> {state.Morale} ({reason}).{warning}");
        }
    }
}
