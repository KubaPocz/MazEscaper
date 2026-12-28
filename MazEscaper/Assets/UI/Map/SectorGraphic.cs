using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wypełnienie jednej strefy na okrągłej mapie. Prostokąt grafiki to cała mapa, a kliknięcia i podpowiedzi
    /// łapie tylko sam kształt strefy.
    /// Zmienia: tylko własną siatkę. Używane przez: LabyrinthMapView.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SectorGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        private SectorShape shape;

        public void SetShape(SectorShape value)
        {
            shape = value;
            SetVerticesDirty();
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            return shape != null
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local)
                && MapGeometry.Contains(shape, (local - rectTransform.rect.center) / Radius);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (shape == null)
                return;
            Vector2 center = rectTransform.rect.center;
            if (shape.InnerRing == 0)
            {
                float half = (float)RingGeometry.SettlementHalfSide;
                AddFan(mesh, center, new[] { new Vector2(-half, -half), new Vector2(-half, half), new Vector2(half, half), new Vector2(half, -half) });
                return;
            }
            // Pas między wewnętrznym a zewnętrznym łukiem; w pierwszym kręgu od środka, bo osada leży na wierzchu.
            double from = shape.StartAngle;
            double to = shape.StartAngle + shape.Sweep;
            List<Vector2> outer = MapGeometry.Arc(RingGeometry.OuterRadius(shape.OuterRing), from, to);
            List<Vector2> inner = MapGeometry.Arc(shape.InnerRing == 1 ? 0 : RingGeometry.InnerRadius(shape.InnerRing), from, to);
            for (int i = 0; i < outer.Count; i++)
            {
                mesh.AddVert(center + inner[i] * Radius, color, Vector2.zero);
                mesh.AddVert(center + outer[i] * Radius, color, Vector2.zero);
                if (i == 0)
                    continue;
                int next = i * 2;
                mesh.AddTriangle(next - 2, next - 1, next + 1);
                mesh.AddTriangle(next - 2, next + 1, next);
            }
        }

        private float Radius
        {
            get { return Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) / 2f; }
        }

        private void AddFan(VertexHelper mesh, Vector2 center, IReadOnlyList<Vector2> points)
        {
            foreach (Vector2 point in points)
                mesh.AddVert(center + point * Radius, color, Vector2.zero);
            for (int i = 2; i < points.Count; i++)
                mesh.AddTriangle(0, i - 1, i);
        }
    }
}
