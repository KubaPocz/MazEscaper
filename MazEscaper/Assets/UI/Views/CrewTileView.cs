using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek osadnika przy wyborze ekipy: miejsce na zdjęcie (na razie inicjał), imię, pod nim cecha
    /// i statusy albo powód, dla którego nie może iść. Wybrany kafelek ma niebieską obwódkę i tło.
    /// Zmienia: tylko własne UI. Kliknięcie zgłasza zdarzeniem Clicked.
    /// </summary>
    public class CrewTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TooltipTrigger tooltip;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(string residentName, string detail, bool selected, bool interactable, string tooltipText)
        {
            nameText.text = residentName;
            initialText.text = residentName.Length > 0 ? residentName.Substring(0, 1) : "?";
            detailText.text = detail;
            button.interactable = interactable;
            background.color = selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = selected ? UiColors.SelectedFill : UiColors.Row;
            if (tooltip != null)
                tooltip.Text = tooltipText;
        }

        // Docelowo zdjęcie osadnika; bez zdjęcia zostaje inicjał na szarym polu.
        public void SetPortrait(Sprite sprite)
        {
            portrait.sprite = sprite;
            portrait.color = sprite != null ? Color.white : UiColors.Placeholder;
            initialText.gameObject.SetActive(sprite == null);
        }
    }
}
