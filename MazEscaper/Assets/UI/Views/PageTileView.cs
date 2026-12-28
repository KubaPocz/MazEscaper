using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek kartki w Dzienniku; znalezioną można kliknąć i przeczytać jeszcze raz.
    /// Zmienia: tylko własne UI; kliknięcie zgłasza Clicked. Używane przez: JournalView.
    /// </summary>
    public class PageTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private PageSlotView slot;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text note;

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
            title.text = entry.Title;
            title.color = entry.IsFound ? UiColors.Text : UiColors.Muted;
            note.text = entry.Note;
        }
    }
}
