using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: nowy okrągły labirynt na każdą rozgrywkę (GDD 6.1, 6.2), odtwarzalny z seeda.
    /// Kroki: podział kręgów na sektory o różnej wielkości, drzewo przejść losowym DFS z osady (każdy sektor osiągalny),
    /// dodatkowe przejścia (pętle i skróty), skróty dla sektorów dalszych niż MaxSectorDistance, z odległości zagrożenie i łup,
    /// na końcu Komora, Wyjście i punkty orientacyjne. Układ, w którym nie da się ich dobrze rozłożyć, jest losowany od nowa.
    /// Zmienia: tylko podany generator losowy. Używane przez: GameState.
    /// </summary>
    public static class LabyrinthGenerator
    {
        private const int LayoutAttempts = 200;
        private const int LandmarkAttempts = 50;
        // Nierówne łuki: największy sektor kręgu bywa ponad dwa razy szerszy od najmniejszego.
        private const int ArcWeightMin = 65;
        private const int ArcWeightMax = 150;
        // Po innej stronie osady: kąt między kierunkami co najmniej taki.
        private const double OtherSideAngle = 90;
        private static readonly ResourceType[] CommonLoot = { ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone };
        private static readonly ResourceType[] RareLoot = { ResourceType.Parts, ResourceType.Medicine };

        public static Labyrinth Generate(GameConfig config, IRandom random)
        {
            for (int attempt = 1; attempt < LayoutAttempts; attempt++)
            {
                Labyrinth labyrinth = BuildLayout(config, random);
                if (PlaceLocations(config, labyrinth, random, true) && PlaceLandmarks(config, labyrinth, random))
                    return labyrinth;
            }
            // Tylko przy liczbach w configu, których nie da się spełnić: lepszy gorszy układ niż brak gry.
            Labyrinth fallback = BuildLayout(config, random);
            PlaceLocations(config, fallback, random, false);
            PlaceLandmarks(config, fallback, random);
            return fallback;
        }

        // Zagrożenie: +1 poziom co ThreatDistancePerLevel kroków od osady, czasem o poziom wyżej.
        public static ThreatLevel ThreatForDistance(GameConfig config, int distance)
        {
            int level = 1 + Math.Max(0, distance - 1) / Math.Max(1, config.ThreatDistancePerLevel);
            return (ThreatLevel)Math.Min((int)ThreatLevel.High, level);
        }

        public static bool OnDifferentSides(Sector a, Sector b)
        {
            return Math.Abs(RingGeometry.Turn(a.Shape.MidAngle, b.Shape.MidAngle)) >= OtherSideAngle;
        }

        private static Labyrinth BuildLayout(GameConfig config, IRandom random)
        {
            List<SectorShape> shapes = SplitRings(config, random);
            List<int>[] walls = RingGeometry.Walls(shapes);
            SortedSet<int>[] passages = CarveSpanningTree(walls, random);
            AddExtraPassages(walls, passages, config, random);
            LimitDistances(walls, passages, config, random);

            double averageArea = 0;
            foreach (SectorShape shape in shapes)
                averageArea += shape.InnerRing > 0 ? RingGeometry.Area(shape) / (shapes.Count - 1) : 0;

            int[] distances = Distances(passages);
            var sectors = new List<Sector> { Sector.Settlement() };
            var letters = new int[RingGeometry.RingCount + 1];
            for (int id = 1; id < shapes.Count; id++)
            {
                SectorShape shape = shapes[id];
                string label = $"{shape.InnerRing}{(char)('A' + letters[shape.InnerRing]++)}";
                bool large = RingGeometry.Area(shape) * 100 >= averageArea * config.LargeSectorPercent;
                ThreatLevel threat = RollThreat(config, random, distances[id]);
                ResourceType loot = RollLootResource(config, random, distances[id]);
                sectors.Add(new Sector(id, label, shape, threat, loot, RollLootAmount(config, random, loot, distances[id], large), isLarge: large));
            }

            var labyrinth = new Labyrinth(sectors);
            for (int id = 0; id < passages.Length; id++)
            {
                foreach (int other in passages[id])
                {
                    if (id < other)
                        labyrinth.Connect(id, other);
                }
            }
            return labyrinth;
        }

        // Osada i trzy kręgi, w kręgu zgodnie z ruchem zegara. Jeden sektor drugiego kręgu sięga też przez trzeci,
        // więc trzeci dzieli się na to, co zostało obok niego.
        private static List<SectorShape> SplitRings(GameConfig config, IRandom random)
        {
            int first = random.NextInt(config.FirstRingMin, config.FirstRingMax + 1);
            int second = random.NextInt(config.SecondRingMin, config.SecondRingMax + 1);
            var shapes = new List<SectorShape>();
            shapes.AddRange(Split(1, random.NextInt(0, SectorShape.FullCircle), SectorShape.FullCircle, first, random));
            List<SectorShape> middle = Split(2, random.NextInt(0, SectorShape.FullCircle), SectorShape.FullCircle, second, random);
            int spanning = random.NextInt(0, middle.Count);
            SectorShape wide = middle[spanning];
            middle[spanning] = new SectorShape(2, 3, wide.StartAngle, wide.Sweep);
            shapes.AddRange(middle);
            shapes.AddRange(Split(3, wide.EndAngle, SectorShape.FullCircle - wide.Sweep, config.SectorCount - first - second, random));

            shapes.Sort((a, b) => a.InnerRing != b.InnerRing ? a.InnerRing.CompareTo(b.InnerRing) : a.MidAngle.CompareTo(b.MidAngle));
            shapes.Insert(Sector.BaseId, SectorShape.Settlement);
            return shapes;
        }

        private static List<SectorShape> Split(int ring, int start, int sweep, int count, IRandom random)
        {
            var weights = new int[count];
            int total = 0;
            for (int i = 0; i < count; i++)
                total += weights[i] = random.NextInt(ArcWeightMin, ArcWeightMax + 1);

            var shapes = new List<SectorShape>();
            int sum = 0;
            int from = 0;
            foreach (int weight in weights)
            {
                sum += weight;
                int to = sweep * sum / total;
                shapes.Add(new SectorShape(ring, ring, start + from, to - from));
                from = to;
            }
            return shapes;
        }

        // GDD 8.1: Komora mechanizmu losowo w zakresie ChamberDistanceMin..Max przejść od osady (jeden element = jeden etap
        // w prototypie), Wyjście w ostatnim kręgu w zakresie ExitDistanceMin..Max i po innej stronie osady niż Komora: droga do Komory
        // nie może przy okazji odkryć Wyjścia, więc po elemencie trzeba ruszyć w nowym kierunku. Wyjście nie ma łupu.
        // Oba tylko w zasięgu wyprawy z noclegiem (ExpeditionRules.MaxReachDistance): inaczej gry nie da się wygrać.
        // strict: false, gdy zakresu nie da się dotrzymać; wtedy najdalszy sektor poniżej zakresu.
        private static bool PlaceLocations(GameConfig config, Labyrinth labyrinth, IRandom random, bool strict)
        {
            Dictionary<int, int> distances = LabyrinthRules.Distances(labyrinth);
            int chamberMax = Math.Min(ExpeditionRules.MaxReachDistance(config, MissionType.Gathering), config.ChamberDistanceMax);
            int chamberMin = Math.Min(config.ChamberDistanceMin, chamberMax);
            // Wyjście trzeba najpierw zmapować i wrócić, więc liczy się zasięg mapowania, nie samej ucieczki.
            int exitMax = Math.Min(ExpeditionRules.MaxReachDistance(config, MissionType.Mapping), config.ExitDistanceMax);
            int exitMin = Math.Min(config.ExitDistanceMin, exitMax);

            Sector chamber = PickAny(labyrinth, random, s => !s.IsBase && distances[s.Id] >= chamberMin && distances[s.Id] <= chamberMax);
            if (chamber == null && !strict)
                chamber = PickFarthest(labyrinth, distances, random, s => !s.IsBase && distances[s.Id] <= chamberMax);
            if (chamber == null)
                return false;

            Sector exit = PickAny(labyrinth, random, s => s != chamber && ClueRules.CanHold(SectorLocation.Exit, s)
                && distances[s.Id] >= exitMin && distances[s.Id] <= exitMax && OnDifferentSides(chamber, s));
            if (exit == null && !strict)
                exit = PickFarthest(labyrinth, distances, random, s => s != chamber && ClueRules.CanHold(SectorLocation.Exit, s) && distances[s.Id] <= exitMax)
                    ?? PickFarthest(labyrinth, distances, random, s => s != chamber && !s.IsBase);
            if (exit == null)
                return false;

            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            exit.Location = SectorLocation.Exit;
            exit.LootRemaining = 0;
            return true;
        }

        // GDD 6.2: punkty orientacyjne, każdy innego rodzaju, nie obok siebie. Układ jest losowany od nowa,
        // dopóki komplet wskazówek nie wskazuje dokładnie jednego sektora dla Komory i dla Wyjścia.
        private static bool PlaceLandmarks(GameConfig config, Labyrinth labyrinth, IRandom random)
        {
            Dictionary<int, int> distances = LabyrinthRules.Distances(labyrinth);
            Sector chamber = EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber);
            Sector exit = EscapeRules.Find(labyrinth, SectorLocation.Exit);
            int count = Math.Min(config.LandmarkCount, Enum.GetValues(typeof(Landmark)).Length - 1);
            for (int attempt = 0; attempt < LandmarkAttempts; attempt++)
            {
                foreach (Sector sector in labyrinth.All)
                    sector.Landmark = Landmark.None;
                var placed = new List<Sector>();
                while (placed.Count < count)
                {
                    Sector sector = PickAny(labyrinth, random, s => !s.IsBase && s.Location == SectorLocation.None
                        && distances[s.Id] >= config.LandmarkDistanceMin && distances[s.Id] <= config.LandmarkDistanceMax
                        && placed.TrueForAll(other => labyrinth.WallDistance(other.Id, s.Id) > 1));
                    if (sector == null)
                        break;
                    placed.Add(sector);
                    sector.Landmark = (Landmark)placed.Count;
                }
                if (placed.Count == count && ClueRules.IsComplete(labyrinth, chamber) && ClueRules.IsComplete(labyrinth, exit))
                    return true;
            }
            return false;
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

        private static Sector PickFarthest(Labyrinth labyrinth, Dictionary<int, int> distances, IRandom random, Func<Sector, bool> allowed)
        {
            int farthest = -1;
            foreach (Sector sector in labyrinth.All)
            {
                if (allowed(sector))
                    farthest = Math.Max(farthest, distances[sector.Id]);
            }
            return PickAny(labyrinth, random, s => allowed(s) && distances[s.Id] == farthest);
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
            // Części i leki to główny powód zbierania (GDD 6.2); resztę osada wytworzy albo ma od startu.
            bool rare = distance >= config.RareLootMinDistance && random.NextInt(0, 100) < config.RareLootPercent;
            ResourceType[] pool = rare ? RareLoot : CommonLoot;
            return pool[random.NextInt(0, pool.Length)];
        }

        // Części (które, losuje PartSystem) i leków jest kilka sztuk, surowca tym więcej, im dalej od osady; w dużym sektorze więcej.
        private static int RollLootAmount(GameConfig config, IRandom random, ResourceType loot, int distance, bool large)
        {
            if (loot == ResourceType.Parts)
                return random.NextInt(config.PartsPerSectorMin, config.PartsPerSectorMax + 1) + (large ? config.LargeSectorExtraParts : 0);
            if (loot == ResourceType.Medicine)
                return random.NextInt(config.MedicinePerSectorMin, config.MedicinePerSectorMax + 1) + (large ? config.LargeSectorExtraMedicine : 0);
            int amount = random.NextInt(config.SectorLootMin, config.SectorLootMax + 1) + config.LootPerDistance * distance;
            return large ? amount * config.LargeSectorLootPercent / 100 : amount;
        }

        private static SortedSet<int>[] CarveSpanningTree(List<int>[] walls, IRandom random)
        {
            var passages = new SortedSet<int>[walls.Length];
            for (int i = 0; i < walls.Length; i++)
                passages[i] = new SortedSet<int>();
            var visited = new HashSet<int> { Sector.BaseId };
            var stack = new Stack<int>();
            stack.Push(Sector.BaseId);
            while (stack.Count > 0)
            {
                int current = stack.Peek();
                List<int> options = walls[current].FindAll(next => !visited.Contains(next));
                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }
                int chosen = options[random.NextInt(0, options.Count)];
                Open(passages, current, chosen);
                visited.Add(chosen);
                stack.Push(chosen);
            }
            return passages;
        }

        // Każda para sąsiadów bez przejścia dostaje je z szansą MazeExtraPassageChance.
        private static void AddExtraPassages(List<int>[] walls, SortedSet<int>[] passages, GameConfig config, IRandom random)
        {
            for (int id = 0; id < walls.Length; id++)
            {
                foreach (int other in walls[id])
                {
                    if (id < other && !passages[id].Contains(other) && random.Chance(config.MazeExtraPassageChance))
                        Open(passages, id, other);
                }
            }
        }

        // Kontrolowana losowość: dopóki jakiś sektor leży dalej niż MaxSectorDistance, najdalszy dostaje przejście do sąsiada,
        // który skraca jego drogę (losowo spośród najbliższych osadzie). Bez takiego sąsiada otwiera się pierwsze brakujące
        // przejście na najkrótszej drodze przez ściany. Każdy krok otwiera nowe przejście, a przez ściany do osady
        // jest najwyżej kilka kroków, więc pętla zawsze się kończy.
        private static void LimitDistances(List<int>[] walls, SortedSet<int>[] passages, GameConfig config, IRandom random)
        {
            int[] toBase = Distances(walls);
            while (true)
            {
                int[] distances = Distances(passages);
                int farthest = 0;
                foreach (int distance in distances)
                    farthest = Math.Max(farthest, distance);
                if (farthest <= config.MaxSectorDistance)
                    return;

                var candidates = new List<int>();
                for (int id = 0; id < distances.Length; id++)
                {
                    if (distances[id] == farthest)
                        candidates.Add(id);
                }
                int far = candidates[random.NextInt(0, candidates.Count)];
                (int from, int to) = Shortcut(walls, passages, distances, toBase, far, random);
                Open(passages, from, to);
            }
        }

        private static (int from, int to) Shortcut(List<int>[] walls, SortedSet<int>[] passages, int[] distances, int[] toBase, int far,
            IRandom random)
        {
            List<int> closer = walls[far].FindAll(next => distances[next] + 1 < distances[far]);
            if (closer.Count > 0)
            {
                int nearest = int.MaxValue;
                foreach (int id in closer)
                    nearest = Math.Min(nearest, distances[id]);
                List<int> best = closer.FindAll(id => distances[id] == nearest);
                return (far, best[random.NextInt(0, best.Count)]);
            }

            int current = far;
            while (current != Sector.BaseId)
            {
                List<int> steps = walls[current].FindAll(next => toBase[next] < toBase[current]);
                foreach (int step in steps)
                {
                    if (!passages[current].Contains(step))
                        return (current, step);
                }
                current = steps[0];
            }
            throw new InvalidOperationException("Prosta droga do osady jest otwarta, a sektor nadal za daleko.");
        }

        private static void Open(SortedSet<int>[] passages, int a, int b)
        {
            passages[a].Add(b);
            passages[b].Add(a);
        }

        // Odległości od osady po podanych połączeniach (ściany albo przejścia).
        private static int[] Distances(IReadOnlyList<IEnumerable<int>> links)
        {
            var distances = new int[links.Count];
            for (int i = 0; i < distances.Length; i++)
                distances[i] = i == Sector.BaseId ? 0 : int.MaxValue;
            var queue = new Queue<int>();
            queue.Enqueue(Sector.BaseId);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (int next in links[current])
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
