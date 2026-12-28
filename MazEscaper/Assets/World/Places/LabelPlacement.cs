using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: rachunek położenia tabliczki, której kawałek wszedł pod panele (górny pasek, lista osadników, wydarzenia).
    /// Zmienia: nic. Używane przez: SettlementPlacesView.
    /// </summary>
    public static class LabelPlacement
    {
        // Przesunięcia w jednej osi: brak ruchu i po dwa na panel (przed jego brzeg albo za niego).
        private const int StepsPerPanel = 2;

        // Najkrótsze przesunięcie, po którym żaden panel nie zasłania tabliczki. Panel, który zasłania sam budynek (anchor),
        // się nie liczy: tabliczka zostaje przy budynku.
        public static Vector2 PushOut(Rect label, Vector2 anchor, IReadOnlyList<Rect> panels, float gap)
        {
            if (IsClear(label, anchor, panels, gap))
                return Vector2.zero;
            Vector2 best = Vector2.zero;
            float bestLength = float.MaxValue;
            int steps = 1 + panels.Count * StepsPerPanel;
            for (int i = 0; i < steps; i++)
            {
                float x = Step(i, panels, gap, 0, label);
                for (int j = 0; j < steps; j++)
                {
                    var push = new Vector2(x, Step(j, panels, gap, 1, label));
                    if (push.sqrMagnitude >= bestLength || !IsClear(new Rect(label.position + push, label.size), anchor, panels, gap))
                        continue;
                    best = push;
                    bestLength = push.sqrMagnitude;
                }
            }
            return best;
        }

        private static float Step(int index, IReadOnlyList<Rect> panels, float gap, int axis, Rect label)
        {
            if (index == 0)
                return 0;
            Rect panel = panels[(index - 1) / StepsPerPanel];
            return (index - 1) % StepsPerPanel == 0
                ? panel.max[axis] + gap - label.min[axis]
                : panel.min[axis] - gap - label.max[axis];
        }

        private static bool IsClear(Rect label, Vector2 anchor, IReadOnlyList<Rect> panels, float gap)
        {
            // Zaokrąglenia: tabliczka dosunięta dokładnie do odstępu nie zachodzi na panel.
            float margin = gap - 0.01f;
            foreach (Rect panel in panels)
            {
                var area = Rect.MinMaxRect(panel.xMin - margin, panel.yMin - margin, panel.xMax + margin, panel.yMax + margin);
                if (area.Overlaps(label) && !panel.Contains(anchor))
                    return false;
            }
            return true;
        }
    }
}
