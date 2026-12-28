using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: karta osoby na ekranie końca gry: inicjał, imię, co ją spotkało i jedno zdanie. Zmienia: tylko własne UI.
    /// Używane przez: EndingView.
    /// </summary>
    public class EpilogueCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private TMP_Text bodyText;

        public void Show(EpilogueCard card)
        {
            initialText.text = card.Name.Substring(0, 1);
            nameText.text = card.Name;
            badgeText.text = card.Badge;
            badgeText.color = EndingColors.Of(card.Tone);
            bodyText.text = card.Text;
        }
    }
}
