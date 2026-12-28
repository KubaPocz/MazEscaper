using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEditor;
using UnityEngine;
using World;

namespace Tests
{
    // Ekipa na makiecie labiryntu: gdzie jest dane miejsce drogi, którędy się dochodzi i czy nikt nie stoi w murze.
    public class CrewRouteTests
    {
        private static CrewRoute Corner()
        {
            return new CrewRoute(new[] { Vector3.zero, new Vector3(10, 0, 0), new Vector3(10, 0, 30) });
        }

        private static void AreClose(Vector3 expected, Vector3 actual)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.001f), $"{expected} a jest {actual}");
        }

        [Test]
        public void Parts_LeadToTargetAndBack()
        {
            CrewRoute route = Corner();
            AreClose(Vector3.zero, route.At(ExpeditionStops.Gate));
            AreClose(new Vector3(10, 0, 10), route.At(0.5f));
            AreClose(new Vector3(10, 0, 30), route.At(ExpeditionStops.Target));
            AreClose(new Vector3(10, 0, 10), route.At(1.5f));
            AreClose(Vector3.zero, route.At(ExpeditionStops.Home));
            AreClose(Vector3.forward, route.DirectionAt(0.5f));
            AreClose(Vector3.back, route.DirectionAt(1.5f));
        }

        [Test]
        public void Approach_KeepsCorners_AndStartsAtGate()
        {
            List<Vector3> there = Corner().Approach(0.5f, 15);
            Assert.AreEqual(3, there.Count);
            AreClose(new Vector3(5, 0, 0), there[0]);
            AreClose(new Vector3(10, 0, 0), there[1]);
            AreClose(new Vector3(10, 0, 10), there[2]);
            AreClose(Vector3.zero, Corner().Approach(0.5f, 500)[0]);

            List<Vector3> back = Corner().Approach(1.9f, 10);
            AreClose(new Vector3(10, 0, 4), back[0]);
            AreClose(new Vector3(10, 0, 0), back[1]);
            AreClose(new Vector3(4, 0, 0), back[2]);
        }

        // Korytarz ma po 9 metrów z każdej strony drogi, a postacie są trzy razy większe niż w osadzie.
        [Test]
        public void Formation_FitsInCorridor()
        {
            for (int count = 1; count <= 8; count++)
            {
                for (int i = 0; i < count; i++)
                    Assert.That(CrewFormation.InMarch(i, count).magnitude * 3, Is.LessThan(9));
            }
        }

        [Test]
        public void Formation_NobodyStandsInAnother()
        {
            for (int count = 2; count <= 8; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    for (int j = 0; j < i; j++)
                    {
                        Assert.That(Vector3.Distance(CrewFormation.InMarch(i, count), CrewFormation.InMarch(j, count)), Is.GreaterThan(0.9f), $"marsz {count}");
                        Assert.That(Vector3.Distance(CrewFormation.AtCamp(i, count), CrewFormation.AtCamp(j, count)), Is.GreaterThan(0.9f), $"oboz {count}");
                    }
                }
            }
        }

        // Strefa, którą ekipa odkrywa, nie zdradza przejść dalej: korytarze zależą tylko od wejścia.
        [Test]
        public void VisitedZone_DoesNotRevealOtherPassages()
        {
            var palette = AssetDatabase.LoadAssetAtPath<LabyrinthPalette>("Assets/World/Labyrinth/LabyrinthPalette.asset");
            Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(7));
            Sector zone = labyrinth.All.First(sector => !sector.IsBase && sector.HasPassage(Sector.BaseId) && sector.Passages.Count > 1);
            Vector3[] before = Visited(labyrinth, zone, palette);
            foreach (int id in zone.Passages.Where(id => id != Sector.BaseId).ToList())
                labyrinth.Disconnect(zone.Id, id);
            CollectionAssert.AreEqual(before, Visited(labyrinth, zone, palette));
        }

        private static Vector3[] Visited(Labyrinth labyrinth, Sector zone, LabyrinthPalette palette)
        {
            var solid = new SolidMesh();
            ZoneModel.BuildVisited(solid, labyrinth, zone, Sector.BaseId, palette);
            Mesh mesh = solid.ToMesh();
            Vector3[] vertices = mesh.vertices;
            Object.DestroyImmediate(mesh);
            return vertices;
        }

        [Test]
        public void RoamingCamera_ReachesWholeLabyrinthFromClose()
        {
            var limits = new CameraLimits { MapHalfSide = 62, MinSize = 9, MaxSize = 38, ZoomStep = 0.88f };
            var overview = new CameraOverview { Pitch = 58, Yaw = 90, Size = 405, MapRadius = 405, ZoomStep = 0.78f };
            var framing = new CameraFraming(limits, 40, 135, Vector2.zero, 24, overview);
            var far = new Vector2(-30, -220);
            framing.FlyTowards(far, 24, 1);
            Assert.That(Vector2.Distance(far, framing.Focus), Is.GreaterThan(100), "bez zgody kamera zostaje nad osada");
            framing.Roams = true;
            while (!framing.FlyTowards(far, 24, 0.2f)) { }
            Assert.That(Vector2.Distance(far, framing.Focus), Is.LessThan(0.01f));
            Assert.AreEqual(0, framing.Distance, 0.001f);
        }
    }
}
