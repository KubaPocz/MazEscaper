using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje DetailRow; puste pola znikają. Wygląd (rozmiary, tło) ustala prefab.
    /// Zmienia: tylko własne UI. Używane przez: widoki okien z listami.
    /// </summary>
    public class DetailRowView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [SerializeField] private TMP_Text side;

        public void Show(DetailRow row)
        {
            icon.gameObject.SetActive(row.IconId.Length > 0);
            if (row.IconId.Length > 0)
            {
                icon.sprite = UiItemIcons.Get(row.IconId);
                icon.color = UiColors.Of(row.Tone);
            }
            portrait.gameObject.SetActive(row.Portrait.HasValue);
            if (row.Portrait.HasValue)
                portrait.Show(row.Portrait.Value);
            Set(iconText, row.IconText);
            Set(title, row.Title);
            Set(text, row.Text);
            Set(side, row.Side);
        }

        private static void Set(TMP_Text field, string value)
        {
            field.gameObject.SetActive(value.Length > 0);
            field.text = value;
        }
    }
}
