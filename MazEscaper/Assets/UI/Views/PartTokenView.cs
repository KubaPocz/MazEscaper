using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: część pasująca do wybranego przedmiotu: ikona i ile sztuk zostało wolnych, a po najechaniu nazwa i działanie.
    /// Przeciąga się go myszką na miejsce na ulepszenie (DragToken); kliknięcie robi to samo.
    /// Wejście: Bind. Zmienia: tylko własne UI. Używane przez: WorkshopDetailsView, PartDropZone.
    /// </summary>
    public class PartTokenView : DragToken
    {
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private TooltipTrigger tooltip;

        public string PartId { get; private set; }
        public bool Fits { get; private set; }

        public event Action<PartTokenView> DragStarted;
        public event Action<PartTokenView> DragEnded;
        public event Action<PartTokenView> Clicked;

        // fits: można ją teraz dołożyć do wybranego przedmiotu (niebieska obwódka).
        public void Bind(string partId, string tooltipText, int spare, bool fits)
        {
            PartId = partId;
            Fits = fits;
            icon.sprite = UiItemIcons.Get(partId);
            countLabel.text = spare.ToString();
            tooltip.Text = tooltipText;
            UiSkin.PaintOutlined(background, fill, fits ? UiColors.Primary : UiColors.ControlBorder, UiColors.Row, UiSkin.RowScale);
            SetDragState(spare > 0, spare == 0);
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
