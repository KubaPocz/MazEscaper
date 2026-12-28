using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek do wybrania: ikona (niekonieczna), nazwa i krótki dopisek. Wybrany ma niebieską obwódkę i tło, niedostępny jest wyszarzony.
    /// Zmienia: tylko własne UI. Używane przez: okno Warsztatu (części, ulepszenia, osoby), ekran startu.
    /// </summary>
    public class ChoiceTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text noteText;

        private string key;

        public event Action<string> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(key));
        }

        // clickableAlways: wyszarzony kafelek też da się otworzyć (część, której osada nie ma).
        public void Show(TileContent content, bool clickableAlways = false)
        {
            key = content.Key;
            nameText.text = content.Name;
            noteText.text = content.Note;
            nameText.color = content.Enabled ? UiColors.Text : UiColors.Muted;
            noteText.color = content.Enabled ? UiColors.TextSoft : UiColors.Muted;
            icon.gameObject.SetActive(content.IconId.Length > 0);
            if (content.IconId.Length > 0)
            {
                icon.sprite = UiItemIcons.Get(content.IconId);
                icon.color = content.Enabled ? UiColors.Text : UiColors.IconDimmed;
            }
            border.color = content.Selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = content.Selected ? UiColors.SelectedFill : content.Enabled ? UiColors.Row : UiColors.RowDimmed;
            button.interactable = content.Enabled || clickableAlways;
        }
    }
}
