using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: pasek w nagłówku stanowiska: ile oczek z potrzebnych do następnego progu premii już leży. Pełny, gdy najwyższy próg jest osiągnięty.
    /// Zmienia: tylko własne UI. Używane przez: StationHeaderView.
    /// </summary>
    public class StationYieldBarView : MonoBehaviour
    {
        [SerializeField] private Image track;
        [SerializeField] private Image fill;

        public void Show(StationYield station)
        {
            track.color = UiColors.ControlBorder;
            fill.color = UiColors.Bonus;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(UiStationText.Progress(station)), 1f);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
