using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: siatka sektorów z przejściami (GDD 6.1, prototyp 5x5 z bazą w środku, GDD 13.1).
    /// Przejścia są dwustronne. Układ tworzy LabyrinthGenerator; testy budują go ręcznie.
    /// Zmienia: tylko przejścia (Connect, przy budowie). Wiedzę gracza trzyma Sector.State.
    /// </summary>
    public class Labyrinth
    {
        private readonly Sector[,] sectors;

        public int Size { get; }
        public GridPosition BasePosition { get; }

        public Sector Base
        {
            get { return Get(BasePosition); }
        }

        // sectors: dokładnie jeden sektor na każde pole siatki, dokładnie jedna baza.
        public Labyrinth(int size, IEnumerable<Sector> sectorList)
        {
            if (size < 1)
                throw new ArgumentOutOfRangeException(nameof(size), "Size must be positive");
            Size = size;
            sectors = new Sector[size, size];

            int count = 0;
            bool hasBase = false;
            foreach (Sector sector in sectorList)
            {
                GridPosition p = sector.Position;
                if (!Contains(p))
                    throw new ArgumentException($"Sector {p} is outside the {size}x{size} grid");
                if (sectors[p.X, p.Y] != null)
                    throw new ArgumentException($"Duplicate sector {p}");
                if (sector.IsBase)
                {
                    if (hasBase)
                        throw new ArgumentException("Labyrinth must have exactly one base");
                    hasBase = true;
                    BasePosition = p;
                }
                sectors[p.X, p.Y] = sector;
                count++;
            }

            if (count != size * size)
                throw new ArgumentException($"Expected {size * size} sectors, got {count}");
            if (!hasBase)
                throw new ArgumentException("Labyrinth must have exactly one base");
        }

        public bool Contains(GridPosition position)
        {
            return position.X >= 0 && position.Y >= 0 && position.X < Size && position.Y < Size;
        }

        public Sector Get(GridPosition position)
        {
            return Contains(position) ? sectors[position.X, position.Y] : null;
        }

        // Wiersz po wierszu, od lewego górnego rogu.
        public IEnumerable<Sector> All
        {
            get
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                        yield return sectors[x, y];
                }
            }
        }

        // Sąsiad za przejściem albo null (brak przejścia lub krawędź mapy).
        public Sector Neighbor(Sector sector, Direction direction)
        {
            return sector.HasPassage(direction) ? Get(sector.Position.Step(direction)) : null;
        }

        // Zmienia stan: otwiera przejście w obie strony.
        public void Connect(GridPosition from, Direction direction)
        {
            GridPosition to = from.Step(direction);
            if (!Contains(from) || !Contains(to))
                throw new ArgumentException($"Passage {from} -> {direction} leaves the grid");
            Get(from).AddPassage(direction);
            Get(to).AddPassage(Directions.Opposite(direction));
        }
    }
}
