using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty okna osadnika: cechy, stres z progami, statusy i historia. Zmienia: nic. Używane przez: SettlerView.
    /// </summary>
    public static class UiSettlerText
    {
        public static string Traits(GameState state, Resident resident)
        {
            var lines = new List<string>();
            foreach (TraitDefinition trait in resident.Traits)
                lines.Add(UiTooltips.TraitLine(state, trait));
            return string.Join("\n", lines);
        }

        // Stres i to, od kiedy szkodzi; próg, który już działa, jest wyróżniony.
        public static string Stress(GameConfig config, Resident resident)
        {
            string pips = $"od {config.StressPipPenaltyMin}%: -{config.StressPipPenalty} oczko";
            string fear = $"od {config.StressFearMin}%: Strach";
            if (resident.Stress >= config.StressFearMin)
                fear = UiText.Colored(UiColors.DangerHex, fear);
            else if (resident.Stress >= config.StressPipPenaltyMin)
                pips = UiText.Colored(UiColors.WarningHex, pips);
            return $"<b>{UiText.Stress(config, resident.Stress)}</b>  {UiText.Colored(UiColors.MutedHex, $"{pips} · {fear}")}";
        }

        public static string Statuses(GameState state, Resident resident)
        {
            var lines = new List<string>();
            foreach (ResidentStatus status in resident.Statuses)
                lines.Add($"{UiText.Status(status.Definition, UiText.StatusLabel(state, status))}: {UiTooltips.StatusEffects(state, status.Definition)}");
            return lines.Count > 0 ? string.Join("\n", lines) : UiText.Colored(UiColors.MutedHex, "Brak");
        }

        public static string History(GameState state, Resident resident, int max)
        {
            List<string> lines = UiHistoryText.Lines(state, resident.Id, max);
            return lines.Count > 0 ? string.Join("\n", lines) : UiText.Colored(UiColors.MutedHex, "Jeszcze nic waznego");
        }
    }
}
