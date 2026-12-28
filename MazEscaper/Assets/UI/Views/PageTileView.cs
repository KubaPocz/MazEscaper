using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek kartki w Dzienniku: numer, a w podpowiedzi dzień wpisu i gdzie leżała; znalezioną można kliknąć i przeczytać jeszcze raz.
    /// Zmienia: tylko własne UI; kliknięcie zgłasza Clicked. Używane przez: JournalView.
    /// </summary>
    public class PageTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private PageSlotView slot;
        [SerializeField] private TMP_Text number;
        [SerializeField] private TooltipTrigger tooltip;

        public event Action<Landmark> Clicked;

        private Landmark landmark;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(landmark));
        }

        public void Show(PageEntry entry)
        {
            landmark = entry.Landmark;
            button.interactable = entry.IsFound;
            slot.Show(entry.IsFound);
            number.text = entry.IsFound ? entry.Number.ToString() : "?";
            number.color = entry.IsFound ? UiColors.Ink : UiColors.Muted;
            tooltip.Text = $"<b>{entry.Title}</b>\n{UiText.Capitalized(entry.Note)}";
        }
    }
}
