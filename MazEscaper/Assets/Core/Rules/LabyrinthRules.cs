using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: co gracz wie o labiryncie i jak daleko jest sektor (GDD 3.2, 6.1).
    /// Droga prowadzi tylko przez znane sektory (zmapowane, zbadane, baza); cel może być nieznany,
    /// jeśli prowadzi do niego przejście ze znanego sektora (granica mapy). Mapowanie odkrywa przejścia,
    /// więc może skrócić drogę do dalszych sektorów.
    /// Zmienia: nic (czyste funkcje).
    /// </summary>
    public static class LabyrinthRules
    {
        // Liczba przejść od bazy do celu po znanych sektorach albo null, gdy nie ma znanej drogi.
        public static int? KnownPathLength(Labyrinth labyrinth, GridPosition target)
        {
            if (!labyrinth.Contains(target))
                return null;
            if (target == labyrinth.BasePosition)
                return 0;

            var distances = new Dictionary<GridPosition, int> { [labyrinth.BasePosition] = 0 };
            var queue = new Queue<Sector>();
            queue.Enqueue(labyrinth.Base);
            while (queue.Count > 0)
            {
                Sector current = queue.Dequeue();
                foreach (Direction direction in Directions.All)
                {
                    Sector next = labyrinth.Neighbor(current, direction);
                    if (next == null || distances.ContainsKey(next.Position))
                        continue;
                    int distance = distances[current.Position] + 1;
                    if (next.Position == target)
                        return distance;
                    distances[next.Position] = distance;
                    // Przez nieznany sektor nie da się iść dalej: nie wiadomo, dokąd prowadzą jego przejścia.
                    if (next.IsKnown)
                        queue.Enqueue(next);
                }
            }
            return null;
        }

        // Nieznany sektor, do którego prowadzi znana droga: cel mapowania.
        public static bool IsFrontier(Labyrinth labyrinth, Sector sector)
        {
            return !sector.IsKnown && KnownPathLength(labyrinth, sector.Position).HasValue;
        }

        // Przejście jest widoczne, gdy zna się przynajmniej jeden z dwóch sektorów, które łączy.
        public static bool IsPassageVisible(Labyrinth labyrinth, Sector sector, Direction direction)
        {
            Sector neighbor = labyrinth.Neighbor(sector, direction);
            return neighbor != null && (sector.IsKnown || neighbor.IsKnown);
        }

        public static int CountInState(Labyrinth labyrinth, SectorState state)
        {
            int count = 0;
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.State == state)
                    count++;
            }
            return count;
        }
    }
}
