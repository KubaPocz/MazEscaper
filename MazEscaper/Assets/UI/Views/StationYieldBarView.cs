using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: pasek sumy oczek w nagłówku stanowiska: wypełnienie do ostatniego progu i kreska na każdym progu premii.
    /// Wejście: Show (config, plon stanowiska z ProductionRules.Station). Zmienia: tylko własne UI.
    /// Używane przez: AssignmentPanelView.
    /// </summary>
    public class StationYieldBarView : MonoBehaviour
    {
        [SerializeField] private Image track;
        [SerializeField] private Image fill;
        [SerializeField] private Image markPrefab;

        private readonly List<Image> marks = new List<Image>();

        public void Show(GameConfig config, StationYield station)
        {
            int full = 1;
            foreach (YieldThreshold threshold in config.YieldThresholds)
                full = Mathf.Max(full, threshold.Pips);
            track.color = UiColors.ControlBorder;
            fill.color = UiColors.Bonus;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01((float)station.Pips / full), 1f);

            while (marks.Count < config.YieldThresholds.Length)
                marks.Add(Instantiate(markPrefab, track.transform));
            for (int i = 0; i < marks.Count; i++)
            {
                bool used = i < config.YieldThresholds.Length;
                marks[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                float x = (float)config.YieldThresholds[i].Pips / full;
                marks[i].rectTransform.anchorMin = new Vector2(x, 0f);
                marks[i].rectTransform.anchorMax = new Vector2(x, 1f);
                marks[i].color = config.YieldThresholds[i].Pips <= station.Pips ? UiColors.DieValue : UiColors.TextSoft;
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
