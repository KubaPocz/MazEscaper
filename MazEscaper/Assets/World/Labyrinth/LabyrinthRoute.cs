using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: droga ekipy przez labirynt jako łamana na mapie: spod bramy osady przez kolejne przejścia i środki stref do celu.
    /// Zmienia: nic (czyste funkcje). Używane przez: LabyrinthModelView.
    /// </summary>
    public static class LabyrinthRoute
    {
        // Początek drogi wewnątrz osady, w tej części odległości do bramy.
        private const float StartShare = 0.35f;

        // path: identyfikatory stref od osady do celu (LabyrinthRules.KnownPath).
        public static List<Vector2> Points(Labyrinth labyrinth, IReadOnlyList<int> path)
        {
            var points = new List<Vector2>();
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 passage = MapLines.PassagePoint(labyrinth, path[i - 1], path[i]);
                if (i == 1)
                    points.Add(passage * StartShare);
                points.Add(passage);
                points.Add(MapGeometry.LabelPoint(labyrinth.Get(path[i]).Shape));
            }
            return points;
        }
    }
}
