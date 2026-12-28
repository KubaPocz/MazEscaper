using System;
using System.Collections.Generic;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace World
{
    /// <summary>
    /// Rola: miejsce w osadzie 3D, które łapie mysz: można na nie upuścić kość, najechać i kliknąć.
    /// Obszar wyznacza BoxCollider na osobnej warstwie, więc drzewa i dachy nie zasłaniają budynku przed kursorem.
    /// Co miejsce znaczy (stanowisko, czynność), mówią Ids; treść tabliczki daje UI.PlaceBadges.
    /// Zmienia: tylko własny obszar. Używane przez: SettlementPlacesView.
    /// </summary>
    [RequireComponent(typeof(BoxCollider), typeof(DieDropZone))]
    public class BuildingPlace : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private static readonly Vector3[] Sides = { Vector3.left, Vector3.right, Vector3.down, Vector3.up, Vector3.back, Vector3.forward };

        // Pierwszy jest główny (patrz PlaceStackView).
        [SerializeField] private string[] ids;
        [SerializeField] private float labelHeight = 4;
        [SerializeField] private BoxCollider area;
        [SerializeField] private DieDropZone dropZone;

        public event Action<bool> Hovered;
        public event Action<DieView> DieDropped;
        public event Action Clicked;

        public IReadOnlyList<string> Ids => ids;
        public Vector3 LabelPoint => transform.position + Vector3.up * labelHeight;
        /// <summary>Promień kręgu, który obejmuje cały budynek.</summary>
        public float Radius => Mathf.Max(area.size.x, area.size.z) / 2;

        /// <summary>Prostokąt ekranu wokół budynku.</summary>
        public Rect ScreenArea(Camera camera)
        {
            // Środki ścian zamiast rogów: rogi obszaru, widziane z ukosa, sięgają daleko poza budynek.
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (Vector3 side in Sides)
            {
                Vector2 point = camera.WorldToScreenPoint(area.transform.TransformPoint(area.center + Vector3.Scale(side, area.size / 2)));
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Awake()
        {
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
        }

        /// <summary>Czy miejsce łapie mysz.</summary>
        public void SetActive(bool active)
        {
            area.enabled = active;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            Hovered?.Invoke(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Hovered?.Invoke(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
                Clicked?.Invoke();
        }

        private void OnDropped(DieView die)
        {
            DieDropped?.Invoke(die);
        }
    }
}
