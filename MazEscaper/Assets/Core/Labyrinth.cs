using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: okrągły labirynt (GDD 6.1): sektory, ich ściany (z kształtów) i przejścia. Numer sektora to jego miejsce na liście,
    /// 0 to osada. Przejście jest dwustronne i możliwe tylko tam, gdzie sektory mają wspólną ścianę.
    /// Układ tworzy LabyrinthGenerator; testy budują go ręcznie.
    /// Zmienia: tylko przejścia (Connect przy budowie, Disconnect: PassageClosingSystem). Wiedzę gracza trzyma Sector.State.
    /// </summary>
    public class Labyrinth
    {
        private readonly List<Sector> sectors;
        private readonly List<int>[] walls;
        // Odległości w sektorach bez względu na przejścia; liczone raz, bo ściany się nie zmieniają.
        private readonly int[][] wallDistances;

        public Sector Base
        {
            get { return sectors[Sector.BaseId]; }
        }

        // Od osady, dalej kręgami.
        public IReadOnlyList<Sector> All
        {
            get { return sectors; }
        }

        public Labyrinth(IEnumerable<Sector> sectorList)
        {
            sectors = new List<Sector>(sectorList);
            if (sectors.Count == 0)
                throw new ArgumentException("Labyrinth needs a settlement");
            var shapes = new List<SectorShape>();
            for (int i = 0; i < sectors.Count; i++)
            {
                if (sectors[i].Id != i)
                    throw new ArgumentException($"Sector at place {i} has id {sectors[i].Id}");
                shapes.Add(sectors[i].Shape);
            }
            walls = RingGeometry.Walls(shapes);
            wallDistances = new int[sectors.Count][];
            for (int i = 0; i < sectors.Count; i++)
                wallDistances[i] = MeasureWalls(i);
        }

        public bool Contains(int id)
        {
            return id >= 0 && id < sectors.Count;
        }

        public Sector Get(int id)
        {
            return Contains(id) ? sectors[id] : null;
        }

        public string LabelOf(int id)
        {
            return Get(id).Label;
        }

        // Sektory za otwartymi przejściami.
        public IEnumerable<Sector> Neighbors(Sector sector)
        {
            foreach (int id in sector.Passages)
                yield return sectors[id];
        }

        // Numery sektorów za ścianą dość długą na przejście, także gdy przejścia nie ma.
        public IReadOnlyList<int> WallsOf(int id)
        {
            return walls[id];
        }

        // Ile ścian trzeba by przejść najkrótszą drogą, bez względu na przejścia (gracz policzy to sam na mapie).
        public int WallDistance(int from, int to)
        {
            return wallDistances[from][to];
        }

        // Zmienia stan: otwiera przejście w obie strony.
        public void Connect(int a, int b)
        {
            if (!Contains(a) || !Contains(b) || !walls[a].Contains(b))
                throw new ArgumentException($"Sectors {a} and {b} do not share a wall");
            sectors[a].AddPassage(b);
            sectors[b].AddPassage(a);
        }

        // Zmienia stan: zamyka przejście w obie strony.
        public void Disconnect(int a, int b)
        {
            if (!Contains(a) || !Contains(b) || !sectors[a].HasPassage(b))
                throw new ArgumentException($"There is no passage between {a} and {b}");
            sectors[a].RemovePassage(b);
            sectors[b].RemovePassage(a);
        }

        private int[] MeasureWalls(int start)
        {
            var distances = new int[sectors.Count];
            for (int i = 0; i < distances.Length; i++)
                distances[i] = i == start ? 0 : int.MaxValue;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int next in walls[current])
                {
                    if (distances[next] != int.MaxValue)
                        continue;
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }
            return distances;
        }
    }
}
