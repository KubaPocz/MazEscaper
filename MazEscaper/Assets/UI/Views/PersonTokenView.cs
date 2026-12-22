using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: osoba z ekipy w oknie decyzji: imię, cecha i stres. Przeciąga się ją myszką na opcję, którą ma się zająć
    /// (DragToken); kliknięcie osoby położonej na opcji zdejmuje ją.
    /// Wejście: Bind. Zmienia: tylko własne UI. Używane przez: ExpeditionDecisionView, PersonDropZone.
    /// </summary>
    public class PersonTokenView : DragToken
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TooltipTrigger tooltip;

        public int ResidentId { get; private set; }

        public event Action<PersonTokenView> DragStarted;
        public event Action<PersonTokenView> DragEnded;
        public event Action<PersonTokenView> Clicked;

        // available: może się jeszcze czymś zająć na tej wyprawie.
        public void Bind(int residentId, string text, string tooltipText, bool available)
        {
            ResidentId = residentId;
            label.text = text;
            tooltip.Text = tooltipText;
            UiSkin.PaintSurface(background, UiColors.ControlBorder, UiSkin.RowScale);
            SetDragState(available, !available);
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
