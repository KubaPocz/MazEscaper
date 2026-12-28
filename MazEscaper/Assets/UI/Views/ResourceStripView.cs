using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: zasoby w jednej linii na górnym pasku (jedzenie i woda z pojemnością, reszta sama ilość);
    /// szczegóły (jutro, bilans, na ile dni) w podpowiedzi. Zastępuje stałą tabelę magazynu.
    /// </summary>
    public class ResourceStripView : GameView
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private TooltipTrigger tooltip;

        public override void Render(GameState state)
        {
            text.text = UiTooltips.ResourceStrip(state);
            tooltip.Text = UiTooltips.ResourceDetails(state);
        }
    }
}
