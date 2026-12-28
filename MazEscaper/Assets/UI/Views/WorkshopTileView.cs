using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ikona części, przedmiotu albo schematu w oknie Warsztatu. Nazwa pokazuje się po najechaniu, kliknięcie wybiera.
    /// Liczba w rogu to sztuki w osadzie, a kartka w rogu znaczy schemat. Przygaszona, gdy do przedmiotu brakuje części.
    /// Zmienia: tylko własne UI. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopTileView : MonoBehaviour
    {
        private const float MissingAlpha = 0.55f;

        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private Image schematicMark;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TooltipTrigger tooltip;

        public WorkshopEntry Entry { get; private set; }

        public event Action<WorkshopEntry> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(Entry));
        }

        public void Bind(WorkshopEntry entry, string entryName, int count, bool selected, bool missing)
        {
            Entry = entry;
            icon.sprite = UiItemIcons.Get(entry.Id);
            schematicMark.sprite = UiItemIcons.Get(UiItemIcons.Schematic);
            schematicMark.gameObject.SetActive(entry.IsSchematic);
            countLabel.text = count > 0 ? count.ToString() : "";
            tooltip.Text = entryName;
            canvasGroup.alpha = missing && !selected ? MissingAlpha : 1f;
            UiSkin.PaintOutlined(background, fill, selected ? UiColors.Primary : UiColors.ControlBorder,
                selected ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
        }
    }
}
