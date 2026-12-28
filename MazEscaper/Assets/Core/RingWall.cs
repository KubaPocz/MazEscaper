using System;

namespace Core
{
    /// <summary>
    /// Rola: wspólna ściana dwóch sektorów na okrągłej mapie: łuk (stały promień At, kąty From-To)
    /// albo odcinek promienia (stały kąt At, promienie From-To). Niezmienna. Tworzy ją RingGeometry.SharedWall.
    /// </summary>
    public readonly struct RingWall
    {
        public bool IsArc { get; }
        public double At { get; }
        public double From { get; }
        public double To { get; }

        public RingWall(bool isArc, double at, double from, double to)
        {
            IsArc = isArc;
            At = at;
            From = from;
            To = to;
        }

        public double Length
        {
            get { return IsArc ? (To - From) * Math.PI / 180 * At : To - From; }
        }
    }
}
