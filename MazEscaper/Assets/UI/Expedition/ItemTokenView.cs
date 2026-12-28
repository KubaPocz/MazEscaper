using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przedmiot na wyprawę: ikona i ile razy da się go jeszcze użyć. Przeciąga się go z tacy na osobę i z powrotem;
    /// kliknięcie robi to samo (DragToken). Zmienia: tylko własne UI. Używane przez: ExpeditionPlanView, CrewSlotView, ItemDropZone.
    /// </summary>
    public class ItemTokenView : DragToken
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text usesText;
        [SerializeField] private TooltipTrigger tooltip;

        public int ItemId { get; private set; }

        public event Action<ItemTokenView> DragStarted;
        public event Action<ItemTokenView> DragEnded;
        public event Action<ItemTokenView> Clicked;

        public void Bind(EquipmentItem item, string tooltipText, bool draggable)
        {
            ItemId = item.Id;
            icon.sprite = UiItemIcons.Get(item.Definition.Id);
            usesText.text = item.UsesLeft.ToString();
            tooltip.Text = tooltipText;
            UiSkin.PaintSurface(background, UiColors.ControlBorder, UiSkin.RowScale);
            SetDragState(draggable, false);
        }

        protected override void OnDragStarted()
        {
            DragStarted?.Invoke(this);
        }

        protected override void OnDragEnded()
        {
            DragEnded?.Invoke(this);
        }

        protected override void OnClicked()
        {
            Clicked?.Invoke(this);
        }
    }
}
