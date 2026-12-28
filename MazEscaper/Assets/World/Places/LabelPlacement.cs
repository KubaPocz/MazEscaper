using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: rachunek położenia tabliczki, której kawałek wszedł pod panel (lista osadników, wydarzenia).
    /// Zmienia: nic. Używane przez: SettlementPlacesView.
    /// </summary>
    public static class LabelPlacement
    {
        // Najkrótsze przesunięcie, po którym panel nie zasłania tabliczki. Gdy pod panelem jest sam budynek (anchor),
        // tabliczka zostaje przy nim.
        public static Vector2 PushOut(Rect label, Vector2 anchor, Rect panel, float gap)
        {
            var area = Rect.MinMaxRect(panel.xMin - gap, panel.yMin - gap, panel.xMax + gap, panel.yMax + gap);
            if (!area.Overlaps(label) || panel.Contains(anchor))
                return Vector2.zero;
            float right = area.xMax - label.xMin;
            float left = area.xMin - label.xMax;
            float up = area.yMax - label.yMin;
            float down = area.yMin - label.yMax;
            float x = right < -left ? right : left;
            float y = up < -down ? up : down;
            return Mathf.Abs(x) < Mathf.Abs(y) ? new Vector2(x, 0) : new Vector2(0, y);
        }
    }
}
