using System;

namespace Core
{
    /// <summary>
    /// Rola: współrzędne sektora w siatce labiryntu (X: kolumna, Y: wiersz, od 0).
    /// Label to nazwa dla gracza: kolumna literą, wiersz liczbą od 1 (np. "B3").
    /// </summary>
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPosition Step(Direction direction)
        {
            return new GridPosition(X + Directions.DeltaX(direction), Y + Directions.DeltaY(direction));
        }

        public string Label
        {
            get { return $"{(char)('A' + X)}{Y + 1}"; }
        }

        public bool Equals(GridPosition other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPosition other && Equals(other);
        }

        public override int GetHashCode()
        {
            return X * 397 ^ Y;
        }

        public static bool operator ==(GridPosition a, GridPosition b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(GridPosition a, GridPosition b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return Label;
        }
    }
}
