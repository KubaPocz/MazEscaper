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
                lines.Add(away.Mission == MissionType.Escape ? "<b>Ucieka z labiryntu</b>" : $"<b>Wraca:</b> dzień {away.ReturnDay}");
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
        public static string StatusEffect(StatusDefinition definition)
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

        // Co się stanie przy wyższym stresie, np. "jeszcze 5% i kosci maja -1 oczko"; próg, który już działa, jest wyróżniony.
        public static string StressHint(GameConfig config, Resident resident)
        {
            if (resident.Stress >= config.StressFearMin)
                return UiText.Colored(UiColors.DangerHex, "Strach: nie idzie na wyprawę");
            if (resident.Stress >= config.StressPipPenaltyMin)
                return UiText.Colored(UiColors.WarningHex, $"-{config.StressPipPenalty} oczko na kości") + $", jeszcze {config.StressFearMin - resident.Stress}% i Strach";
            return $"jeszcze {config.StressPipPenaltyMin - resident.Stress}% i kości mają -{config.StressPipPenalty} oczko";
        }

        public static List<DetailRow> Statuses(GameState state, Resident resident)
        {
            return resident.Statuses.ConvertAll(status => new DetailRow
            {
                IconText = UiText.StatusIconOnly(status.Definition),
                Title = UiText.StatusLabel(state, status),
                Side = StatusEffect(status.Definition),
                Text = UiText.Capitalized(UiTooltips.StatusEffects(state, status.Definition)) + "; " + UiTooltips.StatusEnds(state, status)
            });
        }

        // Najnowsze na górze.
        public static List<DetailRow> History(GameState state, Resident resident, int max)
        {
            List<DetailRow> rows = UiHistoryText.Entries(state, resident.Id, max).ConvertAll(entry => new DetailRow { Title = $"Dzień {entry.day}", Text = entry.text });
            rows.Reverse();
            return rows;
        }
    }
}
