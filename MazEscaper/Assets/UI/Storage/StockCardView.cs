using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: karta surowca w Magazynie: ile jest, ile będzie jutro i jak pełny jest magazyn. Używane przez: StorageView.</summary>
    public class StockCardView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private TMP_Text capacity;
        [SerializeField] private TMP_Text tomorrow;
        [SerializeField] private RectTransform barFill;
        [SerializeField] private Image barImage;
        [SerializeField] private TMP_Text note;

        public void Show(StockCard card)
        {
            icon.sprite = UiItemIcons.Get(card.Entry.IconId);
            icon.color = barImage.color = UiIconPalette.ResourceTint(card.Entry.Resource);
            nameText.text = card.Name;
            amount.text = card.Entry.Amount;
            capacity.text = card.Capacity;
            tomorrow.text = $"jutro {card.Entry.Tomorrow}";
            barFill.anchorMax = new Vector2(Mathf.Clamp01(card.Filled), 1f);
            note.text = card.Note;
        }
    }
}
