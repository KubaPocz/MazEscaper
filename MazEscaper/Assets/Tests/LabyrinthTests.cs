using System;
using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    public class LabyrinthTests
    {
        private static GameConfig Config()
        {
            var config = new GameConfig();
            config.MazeSize = 5;
            config.MazeExtraPassageChance = 0.35f;
            config.ChamberDistanceMin = 5;
            config.ChamberDistanceMax = 7;
            config.ThreatDistancePerLevel = 2;
            config.ThreatBumpChance = 0.30f;
            config.SectorLootMin = 20;
            config.SectorLootMax = 40;
            config.LootPerDistance = 10;
            config.RareLootMinDistance = 3;
            return config;
        }

        private static Dictionary<GridPosition, int> Distances(Labyrinth labyrinth)
        {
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
                    distances[next.Position] = distances[current.Position] + 1;
                    queue.Enqueue(next);
                }
            }
            return distances;
        }

        [Test]
        public void Generate_EverySectorReachableFromBase_ForManySeeds()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(Config(), new SeededRandom(seed));
                Assert.AreEqual(25, Distances(labyrinth).Count, "seed " + seed);
            }
        }

        [Test]
        public void Generate_BaseInCenterExplored_RestUnknown()
        {
            Labyrinth labyrinth = LabyrinthGenerator.Generate(Config(), new SeededRandom(3));

            Assert.AreEqual(new GridPosition(2, 2), labyrinth.BasePosition);
            Assert.AreEqual(SectorState.Explored, labyrinth.Base.State);
            Assert.AreEqual(24, LabyrinthRules.CountInState(labyrinth, SectorState.Unknown));
        }

        [Test]
        public void Generate_SameSeed_SameLayout()
        {
            Labyrinth a = LabyrinthGenerator.Generate(Config(), new SeededRandom(42));
            Labyrinth b = LabyrinthGenerator.Generate(Config(), new SeededRandom(42));

            foreach (Sector sector in a.All)
            {
                Sector other = b.Get(sector.Position);
                Assert.AreEqual(sector.Threat, other.Threat);
                Assert.AreEqual(sector.LootResource, other.LootResource);
                Assert.AreEqual(sector.LootRemaining, other.LootRemaining);
                CollectionAssert.AreEquivalent(sector.Passages, other.Passages);
            }
        }

        // GDD 4.1: części i leki tylko z labiryntu; tu dodatkowo tylko z dalszych sektorów.
        [Test]
        public void Generate_RareLootOnlyFarFromBase_AndLootGrowsWithDistance()
        {
            GameConfig config = Config();
            for (int seed = 1; seed <= 100; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                Dictionary<GridPosition, int> distances = Distances(labyrinth);
                int maxDistance = System.Math.Min(ExpeditionRules.MaxReachDistance(config, MissionType.Gathering), config.ChamberDistanceMax);
                int farthest = 0;
                foreach (int d in distances.Values)
                {
                    if (d <= maxDistance)
                        farthest = System.Math.Max(farthest, d);
                }
                int minDistance = System.Math.Min(config.ChamberDistanceMin, farthest);
                foreach (Sector sector in labyrinth.All)
                {
                    if (sector.IsBase)
                        continue;
                    int distance = distances[sector.Position];
                    if (sector.Location == SectorLocation.MechanismChamber)
                    {
                        Assert.GreaterOrEqual(distance, minDistance, $"seed {seed}: Komora nie blizej niz zakres");
                        Assert.LessOrEqual(distance, maxDistance, $"seed {seed}: Komora nie dalej niz zakres i zasieg wyprawy");
                    }
                    // Wyjście nie ma łupu (cel podróży, nie miejsce zbierania).
                    if (sector.Location == SectorLocation.Exit)
                        continue;
                    if (sector.LootResource == ResourceType.Parts || sector.LootResource == ResourceType.Medicine)
                        Assert.GreaterOrEqual(distance, config.RareLootMinDistance, $"seed {seed} {sector.Label}");
                    if (sector.LootResource == ResourceType.Parts)
                    {
                        Assert.That(sector.LootRemaining, Is.InRange(config.PartsPerSectorMin, config.PartsPerSectorMax));
                        Assert.GreaterOrEqual((int)sector.Threat, (int)LabyrinthGenerator.ThreatForDistance(config, distance));
                        continue;
                    }
                    Assert.GreaterOrEqual(sector.LootRemaining, config.SectorLootMin + config.LootPerDistance * distance);
                    Assert.LessOrEqual(sector.LootRemaining, config.SectorLootMax + config.LootPerDistance * distance);
                    Assert.GreaterOrEqual((int)sector.Threat, (int)LabyrinthGenerator.ThreatForDistance(config, distance));
                }
            }
        }

        [TestCase(1, ThreatLevel.Low)]
        [TestCase(2, ThreatLevel.Low)]
        [TestCase(3, ThreatLevel.Medium)]
        [TestCase(4, ThreatLevel.Medium)]
        [TestCase(5, ThreatLevel.High)]
        [TestCase(9, ThreatLevel.High)]
        public void ThreatForDistance_GrowsEveryTwoSteps(int distance, ThreatLevel expected)
        {
            Assert.AreEqual(expected, LabyrinthGenerator.ThreatForDistance(Config(), distance));
        }

        // Mapa ma własny strumień losowości: rozgrywka (FakeRandom) nie widzi losowań generatora.
        [Test]
        public void GameState_LabyrinthDoesNotConsumeGameRandom()
        {
            var random = new FakeRandom();
            var state = new GameState(new GameConfig(), random);

            Assert.IsNotNull(state.Labyrinth);
            CollectionAssert.IsEmpty(random.ChanceRequests);
        }

        [Test]
        public void KnownPath_GoesOnlyThroughKnownSectors()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            var neighbor = new GridPosition(2, 1);
            var twoAway = new GridPosition(2, 0);

            Assert.AreEqual(1, LabyrinthRules.KnownPathLength(labyrinth, neighbor));
            Assert.IsNull(LabyrinthRules.KnownPathLength(labyrinth, twoAway));
            Assert.IsTrue(LabyrinthRules.IsFrontier(labyrinth, labyrinth.Get(neighbor)));
            Assert.IsFalse(LabyrinthRules.IsFrontier(labyrinth, labyrinth.Get(twoAway)));

            labyrinth.Get(neighbor).State = SectorState.Mapped;

            Assert.AreEqual(2, LabyrinthRules.KnownPathLength(labyrinth, twoAway));
        }

        // Mapowanie odkrywa przejścia: znany skrót skraca drogę.
        [Test]
        public void KnownPath_UsesShortcutOnceMapped()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            labyrinth.Get(new GridPosition(1, 2)).State = SectorState.Mapped;
            labyrinth.Get(new GridPosition(1, 1)).State = SectorState.Mapped;
            labyrinth.Get(new GridPosition(1, 0)).State = SectorState.Mapped;
            var target = new GridPosition(2, 0);

            Assert.AreEqual(4, LabyrinthRules.KnownPathLength(labyrinth, target), "naokolo: B3, B2, B1, C1");

            labyrinth.Get(new GridPosition(2, 1)).State = SectorState.Mapped;

            Assert.AreEqual(2, LabyrinthRules.KnownPathLength(labyrinth, target));
        }

        [Test]
        public void PassageVisible_OnlyWhenOneSideKnown()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            Sector unknown = labyrinth.Get(new GridPosition(2, 1));

            Assert.IsTrue(LabyrinthRules.IsPassageVisible(labyrinth, labyrinth.Base, Direction.North));
            Assert.IsFalse(LabyrinthRules.IsPassageVisible(labyrinth, unknown, Direction.North));
            Assert.IsFalse(LabyrinthRules.IsPassageVisible(labyrinth, labyrinth.Get(new GridPosition(0, 0)), Direction.North),
                "krawedz mapy");
        }

        [Test]
        public void Constructor_RejectsMissingSectorAndTwoBases()
        {
            var sectors = new List<Sector>();
            for (int y = 0; y < 2; y++)
            {
                for (int x = 0; x < 2; x++)
                    sectors.Add(new Sector(new GridPosition(x, y), x == 0 && y == 0, ThreatLevel.Low, ResourceType.Food, 10));
            }

            Assert.Throws<ArgumentException>(() => new Labyrinth(2, sectors.GetRange(0, 3)));

            sectors[3] = new Sector(new GridPosition(1, 1), true, ThreatLevel.Low, ResourceType.Food, 10);
            Assert.Throws<ArgumentException>(() => new Labyrinth(2, sectors));
        }

        [TestCase(0, 0, "A1")]
        [TestCase(2, 2, "C3")]
        [TestCase(4, 1, "E2")]
        public void GridPosition_Label(int x, int y, string expected)
        {
            Assert.AreEqual(expected, new GridPosition(x, y).Label);
        }
    }
}
