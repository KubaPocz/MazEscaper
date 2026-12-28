using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zdjęcie osadnika na szarym polu, takie samo w każdym widoku; bez zdjęcia pokazuje inicjał.
    /// Zmienia: tylko własne UI. Używane przez: widoki z osobami.
    /// </summary>
    public class PortraitView : MonoBehaviour
    {
        [SerializeField] private Image photo;
        [SerializeField] private TMP_Text initialText;

        // away: osoby nie ma dziś w osadzie, więc zdjęcie jest przygaszone.
        public void Show(SettlerPortrait portrait, bool away = false)
        {
            photo.sprite = portrait.Photo;
            photo.gameObject.SetActive(portrait.Photo != null);
            photo.rectTransform.localScale = new Vector3(portrait.Mirrored ? -1f : 1f, 1f, 1f);
            photo.color = away ? UiColors.PhotoDimmed : Color.white;
            initialText.gameObject.SetActive(portrait.Photo == null);
            initialText.text = portrait.Initial;
        }
    }
}
