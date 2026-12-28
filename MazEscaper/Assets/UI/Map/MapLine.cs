using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedna łamana do narysowania na mapie: punkty (promień mapy = 1), grubość w pikselach płótna, kolor
    /// i długość kreski (0 = linia ciągła). Niezmienna. Tworzy ją MapLines, rysuje MapLinesGraphic.
    /// </summary>
    public class MapLine
    {
        public IReadOnlyList<Vector2> Points { get; }
        public float Width { get; }
        public Color Color { get; }
        public float Dash { get; }
        // Zamknięta: ostatni punkt łączy się z pierwszym.
        public bool IsClosed { get; }

        public MapLine(IReadOnlyList<Vector2> points, float width, Color color, float dash = 0f, bool isClosed = false)
        {
            Points = points;
            Width = width;
            Color = color;
            Dash = dash;
            IsClosed = isClosed;
        }
    }
}
