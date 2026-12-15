namespace Core
{
    /// <summary>
    /// Rola: kierunek przejścia między sąsiednimi sektorami. Y rośnie w dół (wiersz 1 jest na górze mapy).
    /// </summary>
    public enum Direction
    {
        North,
        East,
        South,
        West
    }

    public static class Directions
    {
        public static readonly Direction[] All = { Direction.North, Direction.East, Direction.South, Direction.West };

        public static Direction Opposite(Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return Direction.South;
                case Direction.East: return Direction.West;
                case Direction.South: return Direction.North;
                default: return Direction.East;
            }
        }

        public static int DeltaX(Direction direction)
        {
            return direction == Direction.East ? 1 : direction == Direction.West ? -1 : 0;
        }

        public static int DeltaY(Direction direction)
        {
            return direction == Direction.South ? 1 : direction == Direction.North ? -1 : 0;
        }
    }
}
