using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: rysuje łamane mapy (MapLine) jedną siatką. Brzegi linii mają miękki piksel, bo płótno UI nie wygładza krawędzi.
    /// Zmienia: tylko własną siatkę. Używane przez: LabyrinthMapView.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapLinesGraphic : MaskableGraphic
    {
        private const float Softness = 1.2f;

        private IReadOnlyList<MapLine> lines = new List<MapLine>();

        public void SetLines(IReadOnlyList<MapLine> value)
        {
            lines = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) / 2f;
            foreach (MapLine line in lines)
            {
                if (line.Dash <= 0f)
                {
                    AddLine(mesh, Scale(line.Points, rect.center, radius), line);
                    continue;
                }
                float length = MapGeometry.Length(line.Points);
                for (float start = 0f; start < length; start += line.Dash * 1.8f)
                    AddLine(mesh, Scale(MapGeometry.Part(line.Points, start, Mathf.Min(length, start + line.Dash)), rect.center, radius), line);
            }
        }

        private static List<Vector2> Scale(IReadOnlyList<Vector2> points, Vector2 center, float radius)
        {
            var scaled = new List<Vector2>(points.Count);
            foreach (Vector2 point in points)
                scaled.Add(center + point * radius);
            return scaled;
        }

        // Cztery wierzchołki na punkt: miękki brzeg, linia, linia, miękki brzeg.
        private void AddLine(VertexHelper mesh, List<Vector2> points, MapLine line)
        {
            if (points.Count < 2)
                return;
            int first = mesh.currentVertCount;
            Color solid = line.Color * color;
            Color clear = solid;
            clear.a = 0f;
            float inner = Mathf.Max(0f, line.Width / 2f - Softness / 2f);
            float outer = line.Width / 2f + Softness / 2f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 side = Side(points, i, line.IsClosed);
                mesh.AddVert(points[i] - side * outer, clear, Vector2.zero);
                mesh.AddVert(points[i] - side * inner, solid, Vector2.zero);
                mesh.AddVert(points[i] + side * inner, solid, Vector2.zero);
                mesh.AddVert(points[i] + side * outer, clear, Vector2.zero);
            }
            int segments = line.IsClosed ? points.Count : points.Count - 1;
            for (int i = 0; i < segments; i++)
            {
                int a = first + i * 4;
                int b = first + (i + 1) % points.Count * 4;
                for (int strip = 0; strip < 3; strip++)
                {
                    mesh.AddTriangle(a + strip, a + strip + 1, b + strip + 1);
                    mesh.AddTriangle(a + strip, b + strip + 1, b + strip);
                }
            }
        }

        // Prostopadła w punkcie; na załamaniu wydłużona, żeby linia miała wszędzie tę samą grubość.
        private static Vector2 Side(List<Vector2> points, int index, bool closed)
        {
            Vector2 before = Normal(points, index - 1, closed);
            Vector2 after = Normal(points, index, closed);
            if (before == Vector2.zero)
                return after;
            if (after == Vector2.zero)
                return before;
            Vector2 middle = (before + after).normalized;
            return middle / Mathf.Max(0.5f, Vector2.Dot(middle, after));
        }

        // Prostopadła do odcinka od punktu index do następnego; zero, gdy takiego odcinka nie ma.
        private static Vector2 Normal(List<Vector2> points, int index, bool closed)
        {
            int count = points.Count;
            if (!closed && (index < 0 || index >= count - 1))
                return Vector2.zero;
            Vector2 direction = (points[(index + 1 + count) % count] - points[(index + count) % count]).normalized;
            return new Vector2(-direction.y, direction.x);
        }
    }
}
