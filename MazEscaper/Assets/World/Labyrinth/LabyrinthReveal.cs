using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: jak wysoko stoi labirynt przy danym oddaleniu kamery. Z bliska jest schowany, bo mury od strony kamery
    /// zasłaniałyby osadę; przy oddalaniu wyrasta, a mur osady w tym samym czasie się obniża.
    /// Zmienia: nic. Używane przez: LabyrinthModelView, LabyrinthPinsView, SettlementWallsView.
    /// </summary>
    public static class LabyrinthReveal
    {
        // Przy tej części oddalania mury mają już pełną wysokość.
        private const float FullAt = 0.3f;

        /// <summary>0: schowany, 1: pełna wysokość.</summary>
        public static float At(float cameraDistance)
        {
            return Mathf.SmoothStep(0, 1, cameraDistance / FullAt);
        }
    }
}
