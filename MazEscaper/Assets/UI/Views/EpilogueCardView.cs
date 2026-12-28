using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta osoby na ekranie końca gry: zdjęcie, imię, co ją spotkało i jedno zdanie. Zmienia: tylko własne UI.
    /// Używane przez: EndingView.
    /// </summary>
    public class EpilogueCardView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private TMP_Text bodyText;

        public void Show(EpilogueCard card)
        {
            portrait.Show(card.Portrait);
            nameText.text = card.Name;
            badgeText.text = card.Badge;
            badgeText.color = EndingColors.Of(card.Tone);
            bodyText.text = card.Text;
        }
    }
}
