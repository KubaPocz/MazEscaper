using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: rachunek położenia okienka obok budynku, którego dotyczy. Zmienia: nic. Używane przez: BuildingWindowView.
    /// </summary>
    public static class WindowPlacement
    {
        // Lewy dolny róg okienka: z prawej strony celu, a gdy tam się nie mieści, z lewej. Zawsze całe w polu area.
        public static Vector2 Beside(Rect target, Vector2 size, Rect area, float gap)
        {
            float x = target.xMax + gap;
            if (x + size.x > area.xMax)
                x = target.xMin - gap - size.x;
            float y = target.center.y - size.y / 2;
            return new Vector2(Mathf.Clamp(x, area.xMin, Mathf.Max(area.xMin, area.xMax - size.x)), Mathf.Clamp(y, area.yMin, Mathf.Max(area.yMin, area.yMax - size.y)));
        }
    }
}
