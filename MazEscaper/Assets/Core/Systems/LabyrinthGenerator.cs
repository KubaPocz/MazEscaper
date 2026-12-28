using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: nowy układ labiryntu na każdą rozgrywkę (GDD 6.1), odtwarzalny z seeda.
    /// Kroki: drzewo przejść losowym DFS z bazy (każdy sektor osiągalny), dodatkowe przejścia (pętle i skróty),
    /// skróty dla sektorów dalszych niż MaxSectorDistance (kontrolowana losowość: cała mapa w zasięgu gry),
    /// odległość od bazy po przejściach, z niej zagrożenie i surowiec (dalej groźniej i bogaciej,
    /// części i leki tylko daleko od bazy, GDD 4.1).
    /// Zmienia: tylko podany generator losowy. Używane przez: GameState.
    /// </summary>
    public static class LabyrinthGenerator
    {
        private const int LandmarkAttempts = 200;
        private static readonly ResourceType[] CommonLoot = { ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone };
        private static readonly ResourceType[] RareLoot = { ResourceType.Parts, ResourceType.Medicine };

        public static Labyrinth Generate(GameConfig config, IRandom random)
        {
            int size = config.MazeSize;
            var basePosition = new GridPosition(size / 2, size / 2);

            var passages = new List<(GridPosition from, Direction direction)>();
            var connected = new HashSet<(GridPosition, Direction)>();
            void Open(GridPosition from, Direction direction)
            {
                passages.Add((from, direction));
                connected.Add((from, direction));
                connected.Add((from.Step(direction), Directions.Opposite(direction)));
            }

            CarveSpanningTree(size, basePosition, random, Open);
            AddExtraPassages(size, config, random, connected, Open);
            LimitDistances(size, basePosition, config, random, connected, Open);

            Dictionary<GridPosition, int> distances = Distances(size, basePosition, connected);
            var sectors = new List<Sector>();
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var position = new GridPosition(x, y);
                    if (position == basePosition)
                    {
                        sectors.Add(new Sector(position, true, ThreatLevel.Low, ResourceType.Food, 0));
                        continue;
                    }
                    int distance = distances[position];
                    ThreatLevel threat = RollThreat(config, random, distance);
                    ResourceType loot = RollLootResource(config, random, distance);
                    sectors.Add(new Sector(position, false, threat, loot, RollLootAmount(config, random, loot, distance)));
                }
            }

            var labyrinth = new Labyrinth(size, sectors);
            foreach ((GridPosition from, Direction direction) in passages)
                labyrinth.Connect(from, direction);
            PlaceLocations(config, labyrinth, distances, random);
            PlaceLandmarks(config, labyrinth, distances, random);
            return labyrinth;
        }

        // GDD 8.1: Komora mechanizmu losowo w zakresie ChamberDistanceMin..Max przejść od bazy (jeden element =
        // jeden etap w prototypie; gdy w zakresie nie ma sektora, najdalszy poniżej zakresu),
        // Wyjście losowo na brzegu mapy w zakresie ExitDistanceMin..Max (bez brzegu w zakresie: najdalszy brzeg
        // poniżej zakresu, a bez brzegu w zasięgu dowolny sektor w zakresie), inne niż Komora. Wyjście nie ma łupu.
        // Wyjście najpierw po innej stronie bazy niż Komora (OnDifferentSides): droga do Komory nie może
        // przy okazji odkryć Wyjścia, więc po elemencie trzeba ruszyć w nowym kierunku.
        // Oba tylko w zasięgu wyprawy z noclegiem (ExpeditionRules.MaxReachDistance): inaczej gry nie da się wygrać.
        private static void PlaceLocations(GameConfig config, Labyrinth labyrinth, Dictionary<GridPosition, int> distances,
            IRandom random)
        {
            int chamberReach = ExpeditionRules.MaxReachDistance(config, MissionType.Gathering);
            // Wyjście trzeba najpierw zmapować i wrócić, więc liczy się zasięg mapowania, nie samej ucieczki.
            int exitReach = ExpeditionRules.MaxReachDistance(config, MissionType.Mapping);
            int maxDistance = Math.Min(chamberReach, config.ChamberDistanceMax);
            int minDistance = Math.Min(config.ChamberDistanceMin, maxDistance);
            Sector chamber = PickAny(labyrinth, random, s => !s.IsBase
                    && distances[s.Position] >= minDistance && distances[s.Position] <= maxDistance)
                ?? PickFarthest(labyrinth, distances, random, s => !s.IsBase && distances[s.Position] <= maxDistance);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;

            int last = labyrinth.Size - 1;
            bool OnBorder(Sector s) => s.Position.X == 0 || s.Position.Y == 0 || s.Position.X == last || s.Position.Y == last;
            int exitMax = Math.Min(exitReach, config.ExitDistanceMax);
            int exitMin = Math.Min(config.ExitDistanceMin, exitMax);
            bool InExitRange(Sector s) => !s.IsBase && s != chamber
                && distances[s.Position] >= exitMin && distances[s.Position] <= exitMax;
            Sector exit = PickAny(labyrinth, random, s => InExitRange(s) && OnBorder(s)
                    && OnDifferentSides(labyrinth.BasePosition, chamber.Position, s.Position))
                ?? PickFarthest(labyrinth, distances, random, s => !s.IsBase && s != chamber && OnBorder(s)
                    && distances[s.Position] <= exitMax && OnDifferentSides(labyrinth.BasePosition, chamber.Position, s.Position))
                ?? PickAny(labyrinth, random, s => InExitRange(s) && OnBorder(s))
                ?? PickFarthest(labyrinth, distances, random,
                    s => !s.IsBase && s != chamber && OnBorder(s) && distances[s.Position] <= exitMax)
                ?? PickAny(labyrinth, random, InExitRange)
                ?? PickFarthest(labyrinth, distances, random, s => !s.IsBase && s != chamber && distances[s.Position] <= exitMax);
            exit.Location = SectorLocation.Exit;
            exit.LootRemaining = 0;
        }

        // Prototyp 2.0, Etap 5: punkty orientacyjne, każdy innego rodzaju, nie obok siebie. Układ jest losowany od nowa,
        // dopóki komplet wskazówek nie wskazuje dokładnie jednego sektora dla Komory i dla Wyjścia.
        private static void PlaceLandmarks(GameConfig config, Labyrinth labyrinth, Dictionary<GridPosition, int> distances,
            IRandom random)
        {
            Sector chamber = EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber);
            Sector exit = EscapeRules.Find(labyrinth, SectorLocation.Exit);
            int count = Math.Min(config.LandmarkCount, Enum.GetValues(typeof(Landmark)).Length - 1);
            for (int attempt = 0; attempt < LandmarkAttempts; attempt++)
            {
                var placed = new List<Sector>();
                while (placed.Count < count)
                {
                    Sector sector = PickAny(labyrinth, random, s => !s.IsBase && s.Location == SectorLocation.None
                        && distances[s.Position] >= config.LandmarkDistanceMin && distances[s.Position] <= config.LandmarkDistanceMax
                        && placed.TrueForAll(other => ClueRules.GridDistance(other.Position, s.Position) > 1));
                    if (sector == null)
                        break;
                    placed.Add(sector);
                    sector.Landmark = (Landmark)placed.Count;
                }
                if (placed.Count == count && ClueRules.IsComplete(labyrinth, chamber) && ClueRules.IsComplete(labyrinth, exit))
                    return;
                if (attempt < LandmarkAttempts - 1)
                    placed.ForEach(sector => sector.Landmark = Landmark.None);
            }
        }

        // Czy dwa sektory leżą po różnych stronach bazy: kąt między kierunkami z bazy co najmniej 90 stopni.
        public static bool OnDifferentSides(GridPosition basePosition, GridPosition a, GridPosition b)
        {
            int dot = (a.X - basePosition.X) * (b.X - basePosition.X) + (a.Y - basePosition.Y) * (b.Y - basePosition.Y);
            return dot <= 0;
        }

        private static Sector PickAny(Labyrinth labyrinth, IRandom random, Func<Sector, bool> allowed)
        {
            var options = new List<Sector>();
            foreach (Sector sector in labyrinth.All)
            {
                if (allowed(sector))
                    options.Add(sector);
            }
            return options.Count == 0 ? null : options[random.NextInt(0, options.Count)];
        }

        private static Sector PickFarthest(Labyrinth labyrinth, Dictionary<GridPosition, int> distances, IRandom random,
            Func<Sector, bool> allowed)
        {
            var best = new List<Sector>();
            int bestDistance = -1;
            foreach (Sector sector in labyrinth.All)
            {
                if (!allowed(sector))
                    continue;
                int distance = distances[sector.Position];
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    best.Clear();
                }
                if (distance == bestDistance)
                    best.Add(sector);
            }
            return best.Count == 0 ? null : best[random.NextInt(0, best.Count)];
        }

        // Zagrożenie: +1 poziom co ThreatDistancePerLevel kroków od bazy, czasem o poziom wyżej.
        public static ThreatLevel ThreatForDistance(GameConfig config, int distance)
        {
            int level = 1 + Math.Max(0, distance - 1) / Math.Max(1, config.ThreatDistancePerLevel);
            return (ThreatLevel)Math.Min((int)ThreatLevel.High, level);
        }

        private static ThreatLevel RollThreat(GameConfig config, IRandom random, int distance)
        {
            int level = (int)ThreatForDistance(config, distance);
            if (random.Chance(config.ThreatBumpChance))
                level++;
            return (ThreatLevel)Math.Min((int)ThreatLevel.High, level);
        }

        private static ResourceType RollLootResource(GameConfig config, IRandom random, int distance)
        {
            // Części i leki to główny powód zbierania (prototyp 2.0, Etap 4); resztę osada wytworzy albo ma od startu.
            bool rare = distance >= config.RareLootMinDistance && random.NextInt(0, 100) < config.RareLootPercent;
            ResourceType[] pool = rare ? RareLoot : CommonLoot;
            return pool[random.NextInt(0, pool.Length)];
        }

        // Części jest kilka sztuk (które, losuje PartSystem), surowca tym więcej, im dalej od bazy.
        private static int RollLootAmount(GameConfig config, IRandom random, ResourceType loot, int distance)
        {
            if (loot == ResourceType.Parts)
                return random.NextInt(config.PartsPerSectorMin, config.PartsPerSectorMax + 1);
            return random.NextInt(config.SectorLootMin, config.SectorLootMax + 1) + config.LootPerDistance * distance;
        }

        private static void CarveSpanningTree(int size, GridPosition start, IRandom random, Action<GridPosition, Direction> open)
        {
            var visited = new HashSet<GridPosition> { start };
            var stack = new Stack<GridPosition>();
            stack.Push(start);
            var options = new List<Direction>();

            while (stack.Count > 0)
            {
                GridPosition current = stack.Peek();
                options.Clear();
                foreach (Direction direction in Directions.All)
                {
                    GridPosition next = current.Step(direction);
                    if (InGrid(size, next) && !visited.Contains(next))
                        options.Add(direction);
                }

                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                Direction chosen = options[random.NextInt(0, options.Count)];
                GridPosition target = current.Step(chosen);
                open(current, chosen);
                visited.Add(target);
                stack.Push(target);
            }
        }

        // Każda para sąsiadów bez przejścia dostaje je z szansą MazeExtraPassageChance (sprawdzana raz: na wschód i na południe).
        private static void AddExtraPassages(int size, GameConfig config, IRandom random,
            HashSet<(GridPosition, Direction)> connected, Action<GridPosition, Direction> open)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var position = new GridPosition(x, y);
                    foreach (Direction direction in new[] { Direction.East, Direction.South })
                    {
                        if (!InGrid(size, position.Step(direction)) || connected.Contains((position, direction)))
                            continue;
                        if (random.Chance(config.MazeExtraPassageChance))
                            open(position, direction);
                    }
                }
            }
        }

        // Kontrolowana losowość (prototyp 2.0, Etap 1): dopóki jakiś sektor leży dalej niż MaxSectorDistance,
        // najdalszy dostaje przejście do sąsiada, który skraca jego drogę (losowo spośród najbliższych bazy). Bez
        // takiego sąsiada otwiera się pierwsze brakujące przejście na prostej drodze po siatce w stronę bazy.
        // Każdy krok otwiera nowe przejście, a gdy prosta droga jest cała otwarta, odległość nie przekracza
        // odległości po siatce (najwyżej 4 na mapie 5x5), więc pętla zawsze się kończy.
        private static void LimitDistances(int size, GridPosition basePosition, GameConfig config, IRandom random,
            HashSet<(GridPosition, Direction)> connected, Action<GridPosition, Direction> open)
        {
            while (true)
            {
                Dictionary<GridPosition, int> distances = Distances(size, basePosition, connected);
                int farthest = 0;
                foreach (int distance in distances.Values)
                    farthest = Math.Max(farthest, distance);
                if (farthest <= config.MaxSectorDistance)
                    return;

                var candidates = new List<GridPosition>();
                foreach (KeyValuePair<GridPosition, int> pair in distances)
                {
                    if (pair.Value == farthest)
                        candidates.Add(pair.Key);
                }
                candidates.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
                GridPosition far = candidates[random.NextInt(0, candidates.Count)];
                (GridPosition from, Direction direction) = Shortcut(size, basePosition, far, distances, connected, random);
                open(from, direction);
            }
        }

        private static (GridPosition, Direction) Shortcut(int size, GridPosition basePosition, GridPosition far,
            Dictionary<GridPosition, int> distances, HashSet<(GridPosition, Direction)> connected, IRandom random)
        {
            var best = new List<Direction>();
            int bestDistance = int.MaxValue;
            foreach (Direction direction in Directions.All)
            {
                GridPosition next = far.Step(direction);
                if (!InGrid(size, next) || connected.Contains((far, direction)) || distances[next] + 1 >= distances[far])
                    continue;
                if (distances[next] < bestDistance)
                {
                    bestDistance = distances[next];
                    best.Clear();
                }
                if (distances[next] == bestDistance)
                    best.Add(direction);
            }
            if (best.Count > 0)
                return (far, best[random.NextInt(0, best.Count)]);

            GridPosition current = far;
            while (current != basePosition)
            {
                GridPosition? step = null;
                foreach (Direction direction in Directions.All)
                {
                    GridPosition next = current.Step(direction);
                    if (!InGrid(size, next) || GridDistance(next, basePosition) >= GridDistance(current, basePosition))
                        continue;
                    if (!connected.Contains((current, direction)))
                        return (current, direction);
                    step = step ?? next;
                }
                current = step.Value;
            }
            throw new InvalidOperationException("Prosta droga do bazy jest otwarta, a sektor nadal za daleko.");
        }

        private static int GridDistance(GridPosition a, GridPosition b)
        {
            return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        }

        private static Dictionary<GridPosition, int> Distances(int size, GridPosition start, HashSet<(GridPosition, Direction)> connected)
        {
            var distances = new Dictionary<GridPosition, int> { [start] = 0 };
            var queue = new Queue<GridPosition>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (Direction direction in Directions.All)
                {
                    GridPosition next = current.Step(direction);
                    if (!connected.Contains((current, direction)) || distances.ContainsKey(next))
                        continue;
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }
            return distances;
        }

        private static bool InGrid(int size, GridPosition position)
        {
            return position.X >= 0 && position.Y >= 0 && position.X < size && position.Y < size;
        }
    }
}
