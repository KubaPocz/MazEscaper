using System.Collections.Generic;
using System.Text;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: pasek informacji o wydarzeniach w osadzie (GDD 4.9): co trwa dziś, co zapowiedziano na jutro
    /// i które wydarzenia warunkowe grożą (wskaźnik ryzyka). Pełne skutki w podpowiedzi.
    /// Wejście: state.SettlementEvents i warunki (SettlementEventRules). Zmienia: tylko własne UI.
    /// </summary>
    public class EventBarView : GameView
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private TooltipTrigger tooltip;

        public override void Render(GameState state)
        {
            List<SettlementEvent> today = SettlementEventRules.ActiveToday(state);
            List<SettlementEvent> announced = SettlementEventRules.Announced(state);
            List<SettlementEventDefinition> risks = SettlementEventRules.Risks(state);

            var parts = new List<string>();
            Expedition waiting = ExpeditionEventRules.PendingDecision(state);
            if (waiting != null)
                parts.Add($"<b>Decyzja: wyprawa {waiting.Target.Label} ({waiting.PendingEvent.Definition.Name})</b>");
            foreach (SettlementEvent settlementEvent in today)
                parts.Add($"Dzis: {UiTooltips.EventName(settlementEvent.Definition)}{DaysLeft(state, settlementEvent)}");
            foreach (SettlementEvent settlementEvent in announced)
                parts.Add($"Jutro: {UiTooltips.EventName(settlementEvent.Definition)}");
            foreach (SettlementEventDefinition risk in risks)
                parts.Add($"{UiText.Colored(UiColors.DangerHex, "Ryzyko")}: {risk.Name}");

            text.text = parts.Count > 0
                ? string.Join(UiText.Colored(UiColors.MutedHex, "   |   "), parts)
                : UiText.Colored(UiColors.MutedHex, "Spokojnie: brak wydarzen i zapowiedzi");
            tooltip.Text = TooltipText(state, today, announced, risks);
        }

        private static string DaysLeft(GameState state, SettlementEvent settlementEvent)
        {
            int days = settlementEvent.DaysLeftOn(state.CurrentDay);
            return days > 1 ? $" (jeszcze {days} dni)" : "";
        }

        private static string TooltipText(GameState state, List<SettlementEvent> today, List<SettlementEvent> announced,
            List<SettlementEventDefinition> risks)
        {
            var b = new StringBuilder();
            b.AppendLine("<b>Wydarzenia w osadzie</b>");
            foreach (SettlementEvent settlementEvent in today)
                b.AppendLine($"Dzis {UiTooltips.EventName(settlementEvent.Definition)}: {UiTooltips.EventEffects(state, settlementEvent.Definition)}.");
            foreach (SettlementEvent settlementEvent in announced)
                b.AppendLine($"Jutro {UiTooltips.EventName(settlementEvent.Definition)} ({settlementEvent.DurationDays} d): "
                    + $"{UiTooltips.EventEffects(state, settlementEvent.Definition)}. Prognoza magazynu juz to uwzglednia.");
            foreach (SettlementEventDefinition risk in risks)
                b.AppendLine($"Ryzyko {UiTooltips.EventName(risk)} ({UiTooltips.RiskReason(risk)}): {UiTooltips.EventEffects(state, risk)}.");
            b.Append(UiText.Colored(UiColors.MutedHex,
                $"Rano {Mathf.RoundToInt(state.Config.DailyEventChance * 100)}% szansy na wydarzenie; pogoda jest zapowiadana dzien wczesniej."));
            return b.ToString();
        }
    }
}
