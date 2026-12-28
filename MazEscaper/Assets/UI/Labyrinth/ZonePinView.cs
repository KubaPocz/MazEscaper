using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: tabliczka strefy nad makietą labiryntu: ikona łupu z ilością i znak wskazówki; z Shiftem także nazwa.
    /// Zmienia: tylko własne UI; kliknięcie zgłasza zdarzeniem. Używane przez: World.LabyrinthPinsView.
    /// </summary>
    public class ZonePinView : MonoBehaviour
    {
        [SerializeField] private GameObject body;
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private TMP_Text mark;
        [SerializeField] private TooltipTrigger tooltip;

        private ZonePin pin;

        public event Action<int> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(pin.SectorId));
        }

        private void OnEnable()
        {
            DetailsMode.Changed += OnDetailsChanged;
            Refresh();
        }

        private void OnDisable()
        {
            DetailsMode.Changed -= OnDetailsChanged;
        }

        public void Show(ZonePin content)
        {
            pin = content;
            Refresh();
        }

        private void OnDetailsChanged(bool shown)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (pin == null)
                return;
            bool details = DetailsMode.Shown;
            body.SetActive(details || !pin.NameOnly);
            tooltip.Text = pin.Tooltip;
            nameText.gameObject.SetActive(details);
            nameText.text = pin.Name;
            icon.gameObject.SetActive(pin.Loot.HasValue);
            amount.gameObject.SetActive(pin.Loot.HasValue);
            if (pin.Loot.HasValue)
            {
                icon.sprite = UiItemIcons.Get(ResourceEntry.Icon(pin.Loot.Value));
                icon.color = UiIconPalette.ResourceTint(pin.Loot.Value);
                amount.text = pin.Amount;
            }
            string text = details ? pin.FullMark : pin.Mark;
            mark.gameObject.SetActive(text.Length > 0);
            mark.text = text;
            Color edge = pin.Selected ? UiColors.Primary : pin.Clue ? UiColors.MapClue : UiColors.ControlBorder;
            UiSkin.PaintOutlined(border, fill, edge, UiColors.Panel, UiSkin.RowScale);
        }
    }
}
