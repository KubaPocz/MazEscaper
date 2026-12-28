using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: punkt na osi dni z podpisem nad nią albo pod nią. Zmienia: tylko własne UI i swoje miejsce na osi.
    /// Używane przez: EndingView.
    /// </summary>
    public class TimelineMarkView : MonoBehaviour
    {
        [SerializeField] private Image dot;
        [SerializeField] private TMP_Text above;
        [SerializeField] private TMP_Text below;

        public void Show(TimelineMark mark)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(mark.Position, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            Color color = EndingColors.Of(mark.Tone);
            dot.color = color;
            TMP_Text label = mark.IsAbove ? above : below;
            above.gameObject.SetActive(mark.IsAbove);
            below.gameObject.SetActive(!mark.IsAbove);
            label.text = $"{UiText.Colored(UiColors.MutedHex, $"Dzień {mark.Day}")}\n<b>{mark.Text}</b>";
            label.color = color;
        }
    }
}
