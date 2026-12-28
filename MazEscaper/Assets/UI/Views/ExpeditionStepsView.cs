using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: paski zdarzeń wyprawy (jeden na zdarzenie losowe): zielony za ekipą, niebieski czeka na decyzję,
    /// ciemny przed ekipą. Kontener ma HorizontalLayoutGroup; szerokość paska: stała (segmentWidth > 0)
    /// albo równy podział (0). Ten sam element na panelu wyprawy i w oknie decyzji.
    /// </summary>
    public class ExpeditionStepsView : MonoBehaviour
    {
        [SerializeField] private float segmentWidth;
        [SerializeField] private float segmentHeight = 10f;

        private readonly List<Image> segments = new List<Image>();

        public void Show(Expedition expedition)
        {
            (int done, int waiting, int ahead) = UiExpeditionText.EventCounts(expedition);
            int total = done + waiting + ahead;
            while (segments.Count < total)
                segments.Add(CreateSegment());
            for (int i = 0; i < segments.Count; i++)
            {
                segments[i].gameObject.SetActive(i < total);
                segments[i].color = i < done ? UiColors.StepDone : i < done + waiting ? UiColors.StepWaiting : UiColors.StepAhead;
            }
        }

        private Image CreateSegment()
        {
            var go = new GameObject("Step", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(transform, false);
            var layout = go.GetComponent<LayoutElement>();
            layout.preferredHeight = layout.minHeight = segmentHeight;
            if (segmentWidth > 0f)
                layout.preferredWidth = layout.minWidth = segmentWidth;
            else
                layout.flexibleWidth = 1f;
            var image = go.GetComponent<Image>();
            UiSkin.PaintFlat(image, UiColors.StepAhead, UiSkin.PillScale);
            image.raycastTarget = false;
            return image;
        }
    }
}
