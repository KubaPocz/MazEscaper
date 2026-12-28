using System;

namespace Core
{
    /// <summary>
    /// Rola: przejście między dwoma sektorami, niezależnie od kierunku: para (2, 5) i (5, 2) to to samo. Niezmienna.
    /// </summary>
    public readonly struct SectorPair : IEquatable<SectorPair>
    {
        public int First { get; }
        public int Second { get; }

        public SectorPair(int a, int b)
        {
            First = Math.Min(a, b);
            Second = Math.Max(a, b);
        }

        public bool Equals(SectorPair other)
        {
            return First == other.First && Second == other.Second;
        }

        public override bool Equals(object obj)
        {
            return obj is SectorPair other && Equals(other);
        }

        public override int GetHashCode()
        {
            return First * 397 ^ Second;
        }
    }
}
