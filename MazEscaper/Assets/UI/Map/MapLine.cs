using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedna łamana do narysowania na mapie: co znaczy, punkty (promień mapy = 1), grubość w pikselach płótna, kolor
    /// i długość kreski (0 = linia ciągła). Niezmienna. Tworzy ją MapLines, rysuje MapLinesGraphic, a w 3D stawia z niej mury LabyrinthWalls.
    /// </summary>
    public class MapLine
    {
        public MapLineKind Kind { get; }
        public IReadOnlyList<Vector2> Points { get; }
        public float Width { get; }
        public Color Color { get; }
        public float Dash { get; }
        // Zamknięta: ostatni punkt łączy się z pierwszym.
        public bool IsClosed { get; }

        public MapLine(MapLineKind kind, IReadOnlyList<Vector2> points, float width, Color color, float dash = 0f, bool isClosed = false)
        {
            Kind = kind;
            Points = points;
            Width = width;
            Color = color;
            Dash = dash;
            IsClosed = isClosed;
        }
    }
}
