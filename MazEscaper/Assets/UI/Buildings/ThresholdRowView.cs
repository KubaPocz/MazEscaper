using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: wiersz progu premii; ten, który teraz działa, ma niebieską obwódkę. Używane przez: BuildingWindowView.</summary>
    public class ThresholdRowView : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text pips;
        [SerializeField] private TMP_Text bonus;
        [SerializeField] private TMP_Text stateText;

        public void Show(ThresholdRow row)
        {
            pips.text = row.Pips;
            bonus.text = row.Bonus;
            stateText.text = row.State;
            bonus.color = row.Current ? UiColors.Text : UiColors.TextSoft;
            UiSkin.PaintOutlined(border, fill, row.Current ? UiColors.Primary : UiColors.ControlBorder,
                row.Current ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
        }
    }
}
