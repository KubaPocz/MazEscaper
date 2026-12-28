using System.Collections.Generic;
using System.Text;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: dziennik zdarzeń pogrupowany po dniach, najnowszy dzień na górze
    /// (w dniu wpisy w kolejności, w jakiej się działy). Statusy i zasoby wyróżnia LogHighlighter.
    /// Wejście: state.EventLog. Zmienia: tylko własne UI.
    /// </summary>
    public class EventLogView : GameView
    {
        [SerializeField] private TMP_Text logText;
        [SerializeField] private ScrollRect scrollRect;

        private readonly StringBuilder builder = new StringBuilder();
        private int renderedCount = -1;
        private LogHighlighter highlighter;
        private GameContent highlighterContent;

        public override void Render(GameState state)
        {
            IReadOnlyList<EventLogEntry> entries = state.EventLog.Entries;
            if (entries.Count == renderedCount)
                return;
            renderedCount = entries.Count;

            if (highlighter == null || highlighterContent != state.Content)
            {
                highlighter = new LogHighlighter(state.Content);
                highlighterContent = state.Content;
            }

            builder.Clear();
            int end = entries.Count;
            while (end > 0)
            {
                int day = entries[end - 1].Day;
                int start = end;
                while (start > 0 && entries[start - 1].Day == day)
                    start--;

                builder.AppendLine($"<b>Dzien {day}</b>");
                for (int i = start; i < end; i++)
                    builder.AppendLine($"<color={UiColors.MutedHex}>{UiText.PhaseName(entries[i].Phase)}:</color> {highlighter.Highlight(entries[i].Text)}");
                builder.AppendLine();
                end = start;
            }
            logText.text = builder.ToString();

            // Najnowszy dzień jest na górze, więc po nowych wpisach przewijamy do góry.
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }
}
