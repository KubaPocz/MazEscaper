using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: co gracz wie o labiryncie i jak daleko jest sektor (GDD 3.2, 6.1).
    /// Znana droga prowadzi tylko przez znane sektory (zmapowane, zbadane, osada); cel może być nieznany,
    /// jeśli prowadzi do niego przejście ze znanego sektora (granica mapy). Mapowanie odkrywa przejścia,
    /// więc może skrócić drogę do dalszych sektorów.
    /// without: liczy tak, jakby tego przejścia już nie było (PassageClosingRules).
    /// Zmienia: nic (czyste funkcje).
    /// </summary>
    public static class LabyrinthRules
    {
        // Liczba przejść od osady do celu po znanych sektorach albo null, gdy nie ma znanej drogi.
        public static int? KnownPathLength(Labyrinth labyrinth, int target, SectorPair? without = null)
        {
            List<int> path = KnownPath(labyrinth, target, without);
            return path != null ? path.Count - 1 : (int?)null;
        }

        // Kolejne sektory najkrótszej znanej drogi, od osady do celu, albo null. Tą drogą idzie wyprawa.
        public static List<int> KnownPath(Labyrinth labyrinth, int target, SectorPair? without = null)
        {
            if (!labyrinth.Contains(target))
                return null;
            // Przez nieznany sektor nie da się iść dalej: nie wiadomo, dokąd prowadzą jego przejścia.
            Dictionary<int, int> previous = Search(labyrinth, sector => sector.IsKnown, without, Sector.BaseId);
            if (!previous.ContainsKey(target))
                return null;
            var path = new List<int> { target };
            while (path[path.Count - 1] != Sector.BaseId)
                path.Add(previous[path[path.Count - 1]]);
            path.Reverse();
            return path;
        }

        // Prawdziwe odległości od sektora from, bez względu na wiedzę gracza. Brak wpisu: sektor odcięty.
        public static Dictionary<int, int> Distances(Labyrinth labyrinth, SectorPair? without = null, int from = Sector.BaseId)
        {
            var distances = new Dictionary<int, int>();
            // Search dopisuje sektory w kolejności odwiedzin, więc poprzednik ma już odległość.
            foreach (KeyValuePair<int, int> step in Search(labyrinth, sector => true, without, from))
                distances[step.Key] = step.Key == from ? 0 : distances[step.Value] + 1;
            return distances;
        }

        // Nieznany sektor, do którego prowadzi znana droga: cel mapowania.
        public static bool IsFrontier(Labyrinth labyrinth, Sector sector)
        {
            return !sector.IsKnown && KnownPathLength(labyrinth, sector.Id).HasValue;
        }

        // Przejście jest widoczne, gdy zna się przynajmniej jeden z dwóch sektorów, które łączy.
        public static bool IsPassageVisible(Labyrinth labyrinth, SectorPair passage)
        {
            Sector first = labyrinth.Get(passage.First);
            return first.HasPassage(passage.Second) && (first.IsKnown || labyrinth.Get(passage.Second).IsKnown);
        }

        // Każde przejście raz.
        public static List<SectorPair> Passages(Labyrinth labyrinth)
        {
            var passages = new List<SectorPair>();
            foreach (Sector sector in labyrinth.All)
            {
                foreach (int other in sector.Passages)
                {
                    if (sector.Id < other)
                        passages.Add(new SectorPair(sector.Id, other));
                }
            }
            return passages;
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

        // Przeszukiwanie wszerz od sektora from: sektor -> poprzedni na najkrótszej drodze.
        private static Dictionary<int, int> Search(Labyrinth labyrinth, System.Predicate<Sector> canPass, SectorPair? without, int from)
        {
            var previous = new Dictionary<int, int> { [from] = from };
            var queue = new Queue<Sector>();
            queue.Enqueue(labyrinth.Get(from));
            while (queue.Count > 0)
            {
                Sector current = queue.Dequeue();
                foreach (Sector next in labyrinth.Neighbors(current))
                {
                    if (previous.ContainsKey(next.Id) || without.HasValue && without.Value.Equals(new SectorPair(current.Id, next.Id)))
                        continue;
                    previous[next.Id] = current.Id;
                    if (canPass(next))
                        queue.Enqueue(next);
                }
            }
            return previous;
        }
    }
}
