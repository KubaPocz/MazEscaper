using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna kość mieszkańca na ekranie przydziału: liczba oczek (już z premiami i karami), kreski progu plonu
    /// i znaczek zmiany oczek (+1 premia, -1 kara). Kość przeciąga się myszką na pole (drag and drop);
    /// kliknięcie kości położonej na polu zgłasza chęć zdjęcia.
    /// Wejście: Bind (wartości policzone przez wiersz z reguł Core).
    /// Zmienia: tylko własne UI i położenie w czasie przeciągania; stan gry zmienia kontroler po upuszczeniu.
    /// Używane przez: AssignmentRowView (pula kości wiersza), ExpeditionDecisionView (pula ekipy), DieDropZone (rozpoznaje upuszczoną kość).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DieView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private const float DraggedAlpha = 0.9f;
        private const float WastedAlpha = 0.35f;
        private const int NoResident = -1;

        [SerializeField] private Image face;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Image[] tierBars;
        [SerializeField] private Image badge;
        [SerializeField] private TMP_Text badgeText;
        [SerializeField] private CanvasGroup canvasGroup;

        private Transform homeParent;
        private int homeIndex;
        private float restAlpha = 1f;
        private Canvas rootCanvas;

        public int ResidentId { get; private set; }
        public int DieIndex { get; private set; }
        public bool Draggable { get; private set; }
        public bool IsDragging { get; private set; }

        public event Action<DieView> DragStarted;
        public event Action<DieView> DragEnded;
        public event Action<DieView> Clicked;

        // shownValue: oczka po premiach i karach; pipDelta: różnica względem rzutu (znaczek);
        // wasted: kość dziś przepada (dzień wolny), więc jest przygaszona.
        public void Bind(int residentId, int dieIndex, int shownValue, DieTier tier, int pipDelta, bool draggable, bool wasted = false)
        {
            ResidentId = residentId;
            DieIndex = dieIndex;
            Draggable = draggable;
            face.color = UiColors.DieFace;
            value.color = UiColors.DieValue;
            value.text = shownValue.ToString();
            int lit = (int)tier + 1;
            for (int i = 0; i < tierBars.Length; i++)
                tierBars[i].color = i < lit ? UiColors.DieTierOn : UiColors.DieTierOff;
            badge.gameObject.SetActive(pipDelta != 0);
            if (pipDelta != 0)
            {
                badge.color = pipDelta > 0 ? UiColors.Bonus : UiColors.PipPenalty;
                badgeText.color = pipDelta > 0 ? UiColors.DieValue : UiColors.DieFace;
                badgeText.text = pipDelta > 0 ? $"+{pipDelta}" : pipDelta.ToString();
            }
            restAlpha = wasted ? WastedAlpha : 1f;
            canvasGroup.alpha = restAlpha;
        }

        // Kość z puli ekipy: same oczka, bez progu plonu i znaczka; niedostępna (wydana) jest przygaszona.
        public void BindPlain(int dieIndex, int shownValue, bool available)
        {
            Bind(NoResident, dieIndex, shownValue, DieTier.Low, 0, available, !available);
            foreach (Image bar in tierBars)
                bar.gameObject.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Draggable)
                return;
            IsDragging = true;
            homeParent = transform.parent;
            homeIndex = transform.GetSiblingIndex();
            rootCanvas = GetComponentInParent<Canvas>().rootCanvas;

            // Kość wychodzi z układu (siatki) na wierzch płótna i nie łapie promieni, żeby pole pod kursorem dostało upuszczenie.
            var rect = (RectTransform)transform;
            Vector2 size = rect.rect.size;
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = DraggedAlpha;
            Follow(eventData);
            DragStarted?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsDragging)
                Follow(eventData);
        }

        // Upuszczenie (DieDropZone) przychodzi przed końcem przeciągania. Jeśli wiersz przeniósł już kość na nowe miejsce,
        // zostaje tam; inaczej (upuszczenie obok pola albo niedozwolone) wraca, skąd ją wzięto.
        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsDragging)
                return;
            IsDragging = false;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = restAlpha;
            if (rootCanvas != null && transform.parent == rootCanvas.transform)
            {
                if (homeParent == null)
                {
                    Destroy(gameObject);
                    return;
                }
                transform.SetParent(homeParent, false);
                transform.SetSiblingIndex(homeIndex);
            }
            DragEnded?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
                Clicked?.Invoke(this);
        }

        private void Follow(PointerEventData eventData)
        {
            var canvasRect = (RectTransform)rootCanvas.transform;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, eventData.position,
                    eventData.pressEventCamera, out Vector3 world))
                transform.position = world;
        }
    }
}
