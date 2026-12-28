using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: znacznik pory dnia (Dzień albo Wieczór); obecna jest niebieska. Używane przez: DayBoxView.</summary>
    public class PhasePillView : MonoBehaviour
    {
        [SerializeField] private Phase phase;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;

        public void Render(GameState state)
        {
            bool current = state.Phase == phase;
            background.enabled = current;
            label.text = UiText.PhaseName(phase);
            label.fontStyle = current ? FontStyles.Bold : FontStyles.Normal;
            label.color = icon.color = current ? UiColors.Text : UiColors.Muted;
        }
    }
}
