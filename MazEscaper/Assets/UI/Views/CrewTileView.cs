using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: kafelek osadnika przy wyborze ekipy: zdjęcie, imię, pod nim cecha
    /// i statusy albo powód, dla którego nie może iść. Wybrany kafelek ma niebieską obwódkę i tło.
    /// Zmienia: tylko własne UI. Kliknięcie zgłasza zdarzeniem Clicked.
    /// </summary>
    public class CrewTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TooltipTrigger tooltip;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(SettlerPortrait photo, string residentName, string detail, bool selected, bool interactable, string tooltipText)
        {
            nameText.text = residentName;
            portrait.Show(photo);
            detailText.text = detail;
            button.interactable = interactable;
            background.color = selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = selected ? UiColors.SelectedFill : UiColors.Row;
            if (tooltip != null)
                tooltip.Text = tooltipText;
        }
    }
}
