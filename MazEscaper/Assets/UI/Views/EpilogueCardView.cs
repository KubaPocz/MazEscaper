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
        [Tooltip("Gwiazdka: pragnienie spełnione.")]
        [SerializeField] private GameObject wishStar;
        [SerializeField] private TMP_Text bodyText;

        public void Show(EpilogueCard card)
        {
            portrait.Show(card.Portrait);
            nameText.text = card.Name;
            badgeText.text = card.Badge;
            wishStar.SetActive(card.WishFulfilled);
            badgeText.gameObject.SetActive(card.Badge.Length > 0);
            badgeText.color = EndingColors.Of(card.Tone);
            bodyText.text = card.Text;
        }
    }
}
