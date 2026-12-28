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
            config.MazeExtraPassageChance = 0.25f;
            config.ChamberDistanceMin = 5;
            config.ChamberDistanceMax = 6;
            config.ThreatDistancePerLevel = 2;
            config.ThreatBumpChance = 0.30f;
            config.SectorLootMin = 20;
            config.SectorLootMax = 40;
            config.LootPerDistance = 10;
            config.RareLootMinDistance = 3;
            return config;
        }

        [Test]
        public void Generate_EverySectorReachableFromBase_ForManySeeds()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(Config(), new SeededRandom(seed));
                Assert.AreEqual(25, LabyrinthRules.Distances(labyrinth).Count, "seed " + seed);
            }
        }

        [Test]
        public void Generate_BaseInCenterExplored_RestUnknown()
        {
            Labyrinth labyrinth = LabyrinthGenerator.Generate(Config(), new SeededRandom(3));

            Assert.IsTrue(labyrinth.Base.IsBase);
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
                Sector other = b.Get(sector.Id);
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
                Dictionary<int, int> distances = LabyrinthRules.Distances(labyrinth);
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
                    int distance = distances[sector.Id];
                    if (sector.Location == SectorLocation.MechanismChamber)
                    {
                        Assert.GreaterOrEqual(distance, minDistance, $"seed {seed}: Komora nie bliżej niż zakres");
                        Assert.LessOrEqual(distance, maxDistance, $"seed {seed}: Komora nie dalej niż zakres i zasięg wyprawy");
                    }
                    // Wyjście nie ma łupu (cel podróży, nie miejsce zbierania).
                    if (sector.Location == SectorLocation.Exit)
                        continue;
                    if (sector.LootResource == ResourceType.Parts || sector.LootResource == ResourceType.Medicine)
                        Assert.GreaterOrEqual(distance, config.RareLootMinDistance, $"seed {seed} {sector.Label}");
                    if (sector.LootResource == ResourceType.Parts)
                    {
                        Assert.That(sector.LootRemaining, Is.InRange(config.PartsPerSectorMin, config.PartsPerSectorMax + (sector.IsLarge ? config.LargeSectorExtraParts : 0)));
                        Assert.GreaterOrEqual((int)sector.Threat, (int)LabyrinthGenerator.ThreatForDistance(config, distance));
                        continue;
                    }
                    // Leków jest kilka, nie dziesiątki jak surowca: inaczej jedna wyprawa wystarcza na całą grę.
                    if (sector.LootResource == ResourceType.Medicine)
                    {
                        Assert.That(sector.LootRemaining, Is.InRange(config.MedicinePerSectorMin,
                            config.MedicinePerSectorMax + (sector.IsLarge ? config.LargeSectorExtraMedicine : 0)));
                        continue;
                    }
                    int percent = sector.IsLarge ? config.LargeSectorLootPercent : 100;
                    Assert.GreaterOrEqual(sector.LootRemaining, (config.SectorLootMin + config.LootPerDistance * distance) * percent / 100);
                    Assert.LessOrEqual(sector.LootRemaining, (config.SectorLootMax + config.LootPerDistance * distance) * percent / 100);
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
            const int neighbor = TestHelpers.Near;
            const int twoAway = TestHelpers.Beyond;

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
            const int around = 4; // 1D, sąsiad 1A w pierwszym kręgu
            const int aroundBeyond = 12; // 2H, sąsiad 2A w drugim kręgu
            labyrinth.Get(around).State = SectorState.Mapped;
            labyrinth.Get(aroundBeyond).State = SectorState.Mapped;

            CollectionAssert.AreEqual(new[] { Sector.BaseId, around, aroundBeyond, TestHelpers.Beyond },
                LabyrinthRules.KnownPath(labyrinth, TestHelpers.Beyond), "naokolo");

            labyrinth.Get(TestHelpers.Near).State = SectorState.Mapped;

            CollectionAssert.AreEqual(new[] { Sector.BaseId, TestHelpers.Near, TestHelpers.Beyond },
                LabyrinthRules.KnownPath(labyrinth, TestHelpers.Beyond));
        }

        [Test]
        public void PassageVisible_OnlyWhenOneSideKnown()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();

            Assert.IsTrue(LabyrinthRules.IsPassageVisible(labyrinth, new SectorPair(Sector.BaseId, TestHelpers.Near)));
            Assert.IsFalse(LabyrinthRules.IsPassageVisible(labyrinth, new SectorPair(TestHelpers.Near, TestHelpers.Beyond)));

            labyrinth.Disconnect(TestHelpers.Near, Sector.BaseId);
            Assert.IsFalse(LabyrinthRules.IsPassageVisible(labyrinth, new SectorPair(Sector.BaseId, TestHelpers.Near)), "zamknięte");
        }

        [Test]
        public void Labyrinth_RejectsWrongIdsAndPassageWithoutWall()
        {
            var near = new Sector(2, "1A", new SectorShape(1, 1, 0, 90), ThreatLevel.Low, ResourceType.Food, 10);
            Assert.Throws<ArgumentException>(() => new Labyrinth(new[] { Sector.Settlement(), near }));

            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            Assert.Throws<ArgumentException>(() => labyrinth.Connect(Sector.BaseId, TestHelpers.Beyond), "osada nie styka się z drugim kręgiem");
            labyrinth.Disconnect(Sector.BaseId, TestHelpers.Near);
            Assert.Throws<ArgumentException>(() => labyrinth.Disconnect(Sector.BaseId, TestHelpers.Near));
        }

        // GDD 6.1: 24 sektory w kręgach 4-5, 7-8 i reszta, jeden na dwóch kręgach; razem dokładnie wypełniają koło.
        [Test]
        public void Generate_RingsCoverWholeCircle_OneSectorSpansTwo()
        {
            var config = new GameConfig();
            for (int seed = 1; seed <= 300; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                var sweeps = new int[RingGeometry.RingCount + 1];
                var counts = new int[RingGeometry.RingCount + 1];
                var labels = new HashSet<string>();
                int spanning = 0;
                foreach (Sector sector in labyrinth.All)
                {
                    Assert.IsTrue(labels.Add(sector.Label), $"seed {seed}: dwa razy {sector.Label}");
                    if (sector.IsBase)
                        continue;
                    counts[sector.Shape.InnerRing]++;
                    if (sector.Shape.InnerRing != sector.Shape.OuterRing)
                        spanning++;
                    for (int ring = sector.Shape.InnerRing; ring <= sector.Shape.OuterRing; ring++)
                        sweeps[ring] += sector.Shape.Sweep;
                }
                Assert.AreEqual(config.SectorCount + 1, labyrinth.All.Count);
                Assert.That(counts[1], Is.InRange(config.FirstRingMin, config.FirstRingMax), $"seed {seed}");
                Assert.That(counts[2], Is.InRange(config.SecondRingMin, config.SecondRingMax), $"seed {seed}");
                Assert.AreEqual(1, spanning, $"seed {seed}");
                for (int ring = 1; ring <= RingGeometry.RingCount; ring++)
                    Assert.AreEqual(SectorShape.FullCircle, sweeps[ring], $"seed {seed}: krąg {ring}");
            }
        }

        // Duży sektor ma co najmniej połowę pola więcej od przeciętnego.
        [Test]
        public void Generate_LargeSectorsAreReallyLarge()
        {
            var config = new GameConfig();
            int large = 0;
            for (int seed = 1; seed <= 100; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(config, new SeededRandom(seed));
                double total = 0;
                foreach (Sector sector in labyrinth.All)
                    total += sector.IsBase ? 0 : RingGeometry.Area(sector.Shape);
                foreach (Sector sector in labyrinth.All)
                {
                    if (sector.IsBase)
                        continue;
                    Assert.AreEqual(RingGeometry.Area(sector.Shape) >= total / config.SectorCount * 1.5, sector.IsLarge, $"seed {seed}: {sector.Label}");
                    large += sector.IsLarge ? 1 : 0;
                }
            }
            Assert.Greater(large, 100, "przynajmniej jeden na grę");
        }

        [Test]
        public void Walls_NeighboursInRingAndBetweenRings()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, labyrinth.WallsOf(Sector.BaseId));
            CollectionAssert.AreEqual(new[] { 0, 2, 4, 5, 6 }, labyrinth.WallsOf(TestHelpers.Near));
            Assert.AreEqual(2, labyrinth.WallDistance(TestHelpers.Near, TestHelpers.Opposite), "przez osadę");
            Assert.AreEqual(3, labyrinth.WallDistance(Sector.BaseId, TestHelpers.Outer));
        }

        // Sektor na dwóch kręgach sąsiaduje bokiem z sektorami obu kręgów, a nie z niczym nad sobą.
        [Test]
        public void WallLength_SpanningSector_TouchesBothRings()
        {
            var wide = new SectorShape(2, 3, 350, 40);
            Assert.AreEqual(30, wide.EndAngle);
            Assert.Greater(RingGeometry.WallLength(wide, new SectorShape(2, 2, 30, 45)), 0);
            Assert.Greater(RingGeometry.WallLength(new SectorShape(3, 3, 320, 30), wide), 0);
            Assert.AreEqual(0, RingGeometry.WallLength(wide, new SectorShape(3, 3, 40, 30)), "brak wspólnego kata");
            RingWall arc = RingGeometry.SharedWall(new SectorShape(1, 1, 300, 90), wide).Value;
            Assert.IsTrue(arc.IsArc);
            Assert.AreEqual(40, arc.To - arc.From, "przez północ");
        }

        [TestCase(10, 350, -20)]
        [TestCase(350, 10, 20)]
        [TestCase(0, 180, 180)]
        [TestCase(180, 0, 180)]
        public void Turn_ShorterWay_ClockwisePositive(double from, double to, double expected)
        {
            Assert.AreEqual(expected, RingGeometry.Turn(from, to));
        }
    }
}
