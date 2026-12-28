using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty karty strefy obok makiety labiryntu: droga, czas i zapasy na osobę, zanim gracz wybierze ekipę.
    /// Pełny plan układa się w oknie Labiryntu. Zmienia: nic (czyste funkcje). Używane przez: ZoneCardView.
    /// </summary>
    public static class UiZoneCard
    {
        public static List<(string caption, string value)> Rows(GameState state, Sector sector)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            if (active != null && active.Target == sector.Id)
                return UiExpeditionText.ActiveRows(state, active);
            if (!IsReachable(state, sector) || state.Residents.Count == 0)
                return new List<(string, string)>();
            // Jedna osoba na próbę: droga i czas od składu nie zależą, a zapasy wychodzą na osobę.
            var crew = new List<int> { state.Residents[0].Id };
            var plan = new ExpeditionPlan(ExpeditionRules.DefaultMission(state, sector), sector.Id, crew, false, new List<int>());
            List<(string caption, string value)> rows = UiExpeditionPlanText.Rows(state, plan, ExpeditionRules.Estimate(state, plan));
            rows.RemoveAll(row => row.caption != UiExpeditionPlanText.Route && row.caption != UiExpeditionPlanText.Time
                && row.caption != UiExpeditionPlanText.Supplies);
            int last = rows.Count - 1;
            rows[last] = ("Na osobe", rows[last].value);
            return rows;
        }

        public static string Reason(GameState state, Sector sector)
        {
            return IsReachable(state, sector) ? ""
                : UiText.Colored(UiColors.WarningHex, UiExpeditionText.BlockReasonText(state, ExpeditionBlockReason.TargetUnreachable));
        }

        // Puste: przycisku nie ma. Przy wyprawie w toku okno pokazuje ją, a nie plan innej strefy.
        public static string ButtonLabel(GameState state, Sector sector)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            if (active != null)
                return active.Target == sector.Id ? "Pokaz wyprawe" : "";
            if (!IsReachable(state, sector))
                return "";
            return state.Phase == Phase.Evening ? "Zaplanuj wyprawe" : "Zobacz plan";
        }

        private static bool IsReachable(GameState state, Sector sector)
        {
            return LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Id).HasValue;
        }
    }
}
