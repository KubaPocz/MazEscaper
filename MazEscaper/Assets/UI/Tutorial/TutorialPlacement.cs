using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: gdzie stoi podpowiedź względem tego, o czym mówi: z podanej strony, ale zawsze cała na ekranie.
    /// Zmienia: nic (czyste funkcje). Używane przez: TutorialView.
    /// </summary>
    public static class TutorialPlacement
    {
        /// <summary>Środek podpowiedzi. side: kierunek od celu, np. Vector2.up = nad nim.</summary>
        public static Vector2 Beside(Rect target, Vector2 size, Vector2 side, float gap, Rect area)
        {
            Vector2 center = target.center + side * ((target.size + size) / 2 + Vector2.one * gap);
            return new Vector2(Clamp(center.x, size.x / 2, area.xMin, area.xMax), Clamp(center.y, size.y / 2, area.yMin, area.yMax));
        }

        // Gdy obszar jest za mały, liczy się lewy dolny róg.
        private static float Clamp(float center, float half, float min, float max)
        {
            return Mathf.Max(min + half, Mathf.Min(max - half, center));
        }
    }
}
