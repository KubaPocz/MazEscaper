using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: linia do czytania: ikona, nazwa i dopisek pod nią. Zmienia: tylko własne UI. Używane przez: okno Warsztatu.
    /// </summary>
    public class IconLineView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text noteText;

        public void Show(TileContent content)
        {
            icon.sprite = UiItemIcons.Get(content.IconId);
            nameText.text = content.Name;
            noteText.text = content.Note;
        }
    }
}
