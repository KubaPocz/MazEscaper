using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek przedmiotu przy pakowaniu wyprawy: ikona, nazwa, pod nią co załatwi i ile ma użyć. Wybrany ma niebieską obwódkę i tło.
    /// Zmienia: tylko własne UI. Kliknięcie zgłasza zdarzeniem Clicked. Używane przez: ExpeditionPanelView.
    /// </summary>
    public class ItemTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TooltipTrigger tooltip;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(string iconId, string itemName, string detail, bool selected, bool interactable, string tooltipText)
        {
            icon.sprite = UiItemIcons.Get(iconId);
            nameText.text = itemName;
            detailText.text = detail;
            border.color = selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = selected ? UiColors.SelectedFill : UiColors.Row;
            button.interactable = interactable;
            tooltip.Text = tooltipText;
        }
    }
}
