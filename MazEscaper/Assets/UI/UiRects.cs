using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: prostokąt elementu interfejsu w pikselach ekranu (płótno Overlay, więc współrzędne świata to piksele).
    /// Zmienia: nic. Używane przez: tabliczki nad budynkami, samouczek.
    /// </summary>
    public static class UiRects
    {
        public static Rect OnScreen(RectTransform rect)
        {
            Vector2 min = rect.TransformPoint(rect.rect.min);
            Vector2 max = rect.TransformPoint(rect.rect.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Rect Grown(Rect rect, float margin)
        {
            return Rect.MinMaxRect(rect.xMin - margin, rect.yMin - margin, rect.xMax + margin, rect.yMax + margin);
        }

        public static Rect Union(Rect a, Rect b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }
    }
}
