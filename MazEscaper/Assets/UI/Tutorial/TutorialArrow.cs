using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przerywana strzałka po łuku, od rzeczy do miejsca, na które ma trafić. Ciemny brzeg trzyma ją czytelną na trawie.
    /// Zmienia: tylko własny rysunek. Używane przez: TutorialView.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TutorialArrow : MaskableGraphic
    {
        private const int Steps = 60;

        [SerializeField] private float width = 6;
        [SerializeField] private float edge = 3;
        [SerializeField] private float dash = 15;
        [SerializeField] private float headLength = 26;
        [SerializeField] private float headWidth = 30;
        [SerializeField] private Color edgeColor = new Color32(0x1B, 0x22, 0x29, 0xFF);

        private Vector2 from;
        private Vector2 to;

        /// <summary>Punkty w układzie tego obiektu.</summary>
        public void Join(Vector2 start, Vector2 end)
        {
            if (start == from && end == to)
                return;
            from = start;
            to = end;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if ((to - from).sqrMagnitude < headLength * headLength)
                return;
            // Wychodzi w bok, a dochodzi z góry.
            var bend = new Vector2(Mathf.Lerp(from.x, to.x, 0.9f), Mathf.Lerp(from.y, to.y, 0.15f));
            Vector2 way = (to - bend).normalized;
            Vector2 neck = to - way * headLength;
            DrawLine(mesh, bend, neck, edge, edgeColor, false);
            DrawHead(mesh, neck - way * edge, to + way * edge * 2, headWidth / 2 + edge * 1.5f, edgeColor);
            DrawLine(mesh, bend, neck, 0, color, true);
            DrawHead(mesh, neck, to, headWidth / 2, color);
        }

        private void DrawLine(VertexHelper mesh, Vector2 bend, Vector2 end, float grow, Color tint, bool dashed)
        {
            Vector2 last = from;
            float length = 0;
            for (int i = 1; i <= Steps; i++)
            {
                Vector2 next = Curve(from, bend, end, i / (float)Steps);
                if (!dashed || (int)(length / dash) % 2 == 0)
                    DrawPiece(mesh, last, next, width / 2 + grow, tint);
                length += (next - last).magnitude;
                last = next;
            }
        }

        private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, float part)
        {
            return Vector2.Lerp(Vector2.Lerp(a, b, part), Vector2.Lerp(b, c, part), part);
        }

        private static void DrawPiece(VertexHelper mesh, Vector2 a, Vector2 b, float half, Color tint)
        {
            Vector2 side = Vector2.Perpendicular(b - a).normalized * half;
            int first = mesh.currentVertCount;
            mesh.AddVert(a - side, tint, Vector4.zero);
            mesh.AddVert(a + side, tint, Vector4.zero);
            mesh.AddVert(b + side, tint, Vector4.zero);
            mesh.AddVert(b - side, tint, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private static void DrawHead(VertexHelper mesh, Vector2 neck, Vector2 tip, float half, Color tint)
        {
            Vector2 side = Vector2.Perpendicular(tip - neck).normalized * half;
            int first = mesh.currentVertCount;
            mesh.AddVert(neck - side, tint, Vector4.zero);
            mesh.AddVert(neck + side, tint, Vector4.zero);
            mesh.AddVert(tip, tint, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
        }
    }
}
