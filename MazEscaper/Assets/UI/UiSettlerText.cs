using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty o osadniku: okno osadnika (cechy, stres z progami, statusy, historia) i krótkie szczegóły na liście.
    /// Zmienia: nic. Używane przez: SettlerView, SettlerRowBuilder.
    /// </summary>
    public static class UiSettlerText
    {
        // Szczegóły na liście osadników: po jednej krótkiej linii na cechę, stres i status. Pełne opisy są w podpowiedzi i w oknie osadnika.
        // away: wyprawa, na której osoba jest dziś, albo null.
        public static string Brief(GameState state, Resident resident, Expedition away)
        {
            var lines = new List<string>();
            if (away != null)
                lines.Add(away.Mission == MissionType.Escape ? "<b>Ucieka z labiryntu</b>" : $"<b>Wraca:</b> dzien {away.ReturnDay}");
            foreach (TraitDefinition trait in resident.Traits)
                lines.Add(WithEffect($"<b>{trait.Name}</b>", UiText.TraitEffects(trait)));
            lines.Add(WithEffect(UiText.Stress(state.Config, resident.Stress), StressEffect(state.Config, resident)));
            foreach (ResidentStatus status in resident.Statuses)
            {
                string days = status.DaysLeft.HasValue ? $" {status.DaysLeft}d" : "";
                lines.Add(WithEffect(UiText.Status(status.Definition, status.Definition.Name + days), StatusEffect(status.Definition)));
            }
            return string.Join("\n", lines);
        }

        private static string WithEffect(string name, string effect)
        {
            return effect.Length > 0 ? $"{name}: {effect}" : name;
        }

        private static string StressEffect(GameConfig config, Resident resident)
        {
            if (resident.Stress >= config.StressFearMin)
                return "Strach";
            return resident.Stress >= config.StressPipPenaltyMin ? $"-{config.StressPipPenalty} oczko" : "";
        }

        // Tylko najważniejszy skutek dla dzisiejszych kości i pracy.
        private static string StatusEffect(StatusDefinition definition)
        {
            if (definition.BlocksAllWork)
                return "nie pracuje";
            if (definition.DicePenalty > 0)
                return $"-{definition.DicePenalty} {UiTooltips.DiceWord(definition.DicePenalty)}";
            if (definition.PipPenalty > 0)
                return $"-{definition.PipPenalty} oczko";
            if (definition.PipBonus > 0)
                return $"+{definition.PipBonus} oczko";
            return definition.Rerolls > 0 ? $"{definition.Rerolls} przerzut" : "";
        }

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
