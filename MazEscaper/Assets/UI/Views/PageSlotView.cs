using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: rysunek jednej kartki: jasna, gdy znaleziona, pusta ramka, gdy nie. Zmienia: tylko własne UI.
    /// Używane przez: PageTileView, DiaryPageView.
    /// </summary>
    public class PageSlotView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite dashedSprite;

        public void Show(bool found)
        {
            if (found)
            {
                UiSkin.PaintFlat(image, UiColors.Paper, UiSkin.PillScale);
                return;
            }
            image.sprite = dashedSprite;
            image.type = Image.Type.Sliced;
            image.color = UiColors.Muted;
        }
    }
}
