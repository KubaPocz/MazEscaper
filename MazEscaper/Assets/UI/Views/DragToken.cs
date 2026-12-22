using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: wspólne przeciąganie myszką (drag and drop) dla kości i osób: element idzie za kursorem na wierzchu płótna,
    /// a upuszczony obok dozwolonego miejsca wraca, skąd go wzięto.
    /// Zmienia: tylko położenie i przezroczystość elementu; co znaczy upuszczenie, decyduje właściciel (DropZone).
    /// Klasy pochodne: DieView, PersonTokenView.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class DragToken : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private const float DraggedAlpha = 0.9f;
        private const float DimmedAlpha = 0.35f;

        [SerializeField] private CanvasGroup canvasGroup;

        private Transform homeParent;
        private int homeIndex;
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

        // Upuszczenie (DropZone) przychodzi przed końcem przeciągania. Jeśli właściciel przeniósł już element na nowe miejsce,
        // zostaje tam; inaczej (upuszczenie obok pola albo niedozwolone) wraca, skąd go wzięto.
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
            OnDragEnded();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
                OnClicked();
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
