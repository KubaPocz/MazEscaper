using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace World
{
    /// <summary>
    /// Rola: niewidzialna powierzchnia nad labiryntem, która łapie mysz i mówi, w który punkt mapy trafiła.
    /// Zmienia: nic. Używane przez: LabyrinthModelView.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class LabyrinthGround : MonoBehaviour, IPointerMoveHandler, IPointerExitHandler, IPointerClickHandler
    {
        public event Action<Vector2, Vector2> Hovered;
        public event Action Left;
        public event Action<Vector2> Clicked;

        public void OnPointerMove(PointerEventData eventData)
        {
            Hovered?.Invoke(MapPoint(eventData), eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Left?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
                Clicked?.Invoke(MapPoint(eventData));
        }

        private static Vector2 MapPoint(PointerEventData eventData)
        {
            return LabyrinthSpace.ToMap(eventData.pointerCurrentRaycast.worldPosition);
        }
    }
}
