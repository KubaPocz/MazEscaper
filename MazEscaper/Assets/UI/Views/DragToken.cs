using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: wspólne przeciąganie myszką (drag and drop) dla kości i osób: element idzie za kursorem na wierzchu płótna,
    /// a upuszczony obok dozwolonego miejsca wraca, skąd go wzięto.
    /// Puszczony tuż obok miejsca, z którego go wzięto, liczy się jako kliknięcie: ręka często drgnie w czasie klikania.
    /// Zmienia: tylko położenie i przezroczystość elementu; co znaczy upuszczenie, decyduje właściciel (DropZone).
    /// Klasy pochodne: DieView, PersonTokenView.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class DragToken : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private const float DraggedAlpha = 0.9f;
        private const float DimmedAlpha = 0.35f;
        private const float ClickMargin = 0.5f;

        [SerializeField] private CanvasGroup canvasGroup;

        private Transform homeParent;
        private int homeIndex;
        private Rect homeArea;
        private float restAlpha = 1f;
        private Canvas rootCanvas;

        public bool Draggable { get; private set; }
        public bool IsDragging { get; private set; }

        protected abstract void OnDragStarted();
        protected abstract void OnDragEnded();
        protected abstract void OnClicked();

        // dimmed: element dziś nieprzydatny (kość wydana, osoba już zajęta), więc przygaszony.
        protected void SetDragState(bool draggable, bool dimmed)
        {
            Draggable = draggable;
            restAlpha = dimmed ? DimmedAlpha : 1f;
            canvasGroup.alpha = restAlpha;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!Draggable)
                return;
            IsDragging = true;
            homeParent = transform.parent;
            homeIndex = transform.GetSiblingIndex();
            homeArea = ClickArea(eventData.pressEventCamera);
            rootCanvas = GetComponentInParent<Canvas>().rootCanvas;

            // Element wychodzi z układu na wierzch płótna i nie łapie promieni, żeby pole pod kursorem dostało upuszczenie.
            var rect = (RectTransform)transform;
            Vector2 size = rect.rect.size;
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = DraggedAlpha;
            Follow(eventData);
            OnDragStarted();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsDragging)
                Follow(eventData);
        }

        public bool CameFrom(Transform zone)
        {
            return homeParent != null && homeParent.IsChildOf(zone);
        }

        // Upuszczenie na pole (DropZone) kończy przeciąganie, więc OnEndDrag nie ma już nic do zrobienia, a puszczenie nie jest
        // kliknięciem. Puszczony gdzie indziej wraca tutaj.
        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsDragging)
                return;
            ReturnHome();
            if (eventData.button == PointerEventData.InputButton.Left && homeArea.Contains(eventData.position))
                OnClicked();
        }

        /// <summary>
        /// Kończy przeciąganie: element wraca, skąd go wzięto. Pole woła to, zanim zgłosi upuszczenie: właściciel może wtedy
        /// element przenieść albo schować, a schowany nie dostałby już od Unity końca przeciągania i zostałby na wierzchu ekranu.
        /// </summary>
        public void ReturnHome()
        {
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
            OnDragEnded();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
                OnClicked();
        }

        // Miejsce elementu na ekranie z marginesem, w którym puszczenie to jeszcze kliknięcie.
        private Rect ClickArea(Camera eventCamera)
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(eventCamera, corners[2]);
            Vector2 margin = (max - min) * ClickMargin;
            return Rect.MinMaxRect(min.x - margin.x, min.y - margin.y, max.x + margin.x, max.y + margin.y);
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
