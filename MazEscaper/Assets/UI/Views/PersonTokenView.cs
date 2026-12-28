using System;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: osoba, którą przeciąga się myszką (DragToken): z listy osadników do ekipy wyprawy albo znad postaci w labiryncie
    /// na opcję decyzji. Zdjęcie ma zawsze; imię i stres tylko tam, gdzie prefab je ma.
    /// Wejście: Bind, ShowDetails. Zmienia: tylko własne UI i PersonDrag.
    /// Używane przez: SettlerRowView, CrewSlotView, ExpeditionDecisionView, PersonDropZone.
    /// </summary>
    public class PersonTokenView : DragToken
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private StressBarView stressBar;
        [SerializeField] private TooltipTrigger tooltip;

        public int ResidentId { get; private set; }

        public event Action<PersonTokenView> Clicked;

        // dimmed: osoba dziś nieprzydatna (już się czymś zajmowała albo jej nie ma).
        public void Bind(int residentId, SettlerPortrait photo, bool draggable, bool dimmed = false)
        {
            ResidentId = residentId;
            portrait.Show(photo, dimmed);
            SetDragState(draggable, false);
        }

        // stress i thresholds od 0 do 1.
        public void ShowDetails(string residentName, float stress, float[] thresholds, string tooltipText)
        {
            nameText.text = residentName;
            stressBar.Show(stress, thresholds);
            tooltip.Text = tooltipText;
        }

        protected override void OnDragStarted()
        {
            PersonDrag.Begin(this);
        }

        protected override void OnDragEnded()
        {
            PersonDrag.End(this);
        }

        protected override void OnClicked()
        {
            Clicked?.Invoke(this);
        }

        private void OnDisable()
        {
            PersonDrag.End(this);
        }
    }
}
