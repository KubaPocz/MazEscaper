using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co się stanie, gdy gracz upuści trzymaną kość w danym miejscu: nowy wynik albo powód, czemu nie można.
    /// Liczy stan gry bez zmieniania go. Używane przez: PlaceBadgeView.
    /// </summary>
    public class DropPreview
    {
        public bool Allowed { get; private set; }
        /// <summary>Najważniejsze, np. "+20 → +33" albo krótki powód odmowy.</summary>
        public string Value { get; private set; } = "";
        /// <summary>Drugi wiersz: oczka, próg, ryzyko.</summary>
        public string Note { get; private set; } = "";

        // Null: kość już tu leży, więc nie ma czego zapowiadać.
        public static DropPreview Of(GameState state, int residentId, int dieIndex, string targetId)
        {
            if (state.Assignments.TargetOf(residentId, dieIndex) == targetId)
                return null;
            AssignBlockReason reason = AssignmentRules.DropBlockReason(state, residentId, dieIndex, targetId);
            PositionDefinition position = state.Content.FindPosition(targetId);
            var preview = new DropPreview { Allowed = reason == AssignBlockReason.None };
            if (preview.Allowed && position != null)
                preview.ShowYield(state, AssignmentRules.FindResident(state, residentId), dieIndex, position);
            else
                preview.Value = UiTooltips.DropPreview(state, residentId, dieIndex, targetId, reason);
            return preview;
        }

        private void ShowYield(GameState state, Resident resident, int dieIndex, PositionDefinition position)
        {
            StationYield before = ProductionRules.Station(state, position.Id);
            StationYield after = ProductionRules.StationWithDie(state, resident, dieIndex, position.Id);
            string gain = UiText.Bonus($"<b>+{after.Total}</b>");
            Value = before.Pips > 0 ? $"{UiText.Colored(UiColors.MutedHex, "+" + before.Total)} > {gain}" : gain;
            var notes = new List<string> { UiStationText.PipsLine(position, after) };
            int risk = UiTooltips.RiskPercent(state, resident, position.Id);
            if (risk > 0)
                notes.Add(UiText.Colored(UiColors.DangerHex, $"ryzyko {risk}%"));
            Note = string.Join("\n", notes);
        }
    }
}
