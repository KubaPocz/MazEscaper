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
    // Makieta labiryntu 3D: te same kształty co na mapie 2D, bramy osady przy przejściach, tabliczki stref.
    public class LabyrinthModelTests
    {
        private const int Seeds = 200;

        private static LabyrinthPalette Palette()
        {
            return AssetDatabase.LoadAssetAtPath<LabyrinthPalette>("Assets/World/Labyrinth/LabyrinthPalette.asset");
        }

        private static GameState MakeState()
        {
            return TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
        }

        [Test]
        public void Space_MapWorldAndBack()
        {
            var point = new Vector2(0.3f, -0.7f);
            Assert.That(Vector2.Distance(point, LabyrinthSpace.ToMap(LabyrinthSpace.ToWorld(point, 12))), Is.LessThan(0.0001f));
            Vector3 wall = LabyrinthSpace.ToWorld(MapGeometry.OnSettlement(0));
            Assert.AreEqual(LabyrinthSpace.SettlementHalfSide, wall.x, 0.01f, "mur na mapie wypada na murze osady");
        }

        // ---------- mur osady ----------

        [Test]
        public void SettlementWall_CoversEverySideWithoutOverlap()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed));
                List<double> gates = labyrinth.Base.Passages.Select(id => labyrinth.Get(id).Shape.MidAngle).ToList();
                List<SettlementWallPiece> pieces = SettlementWallLayout.Build(gates);
                Assert.AreEqual(gates.Count, pieces.Count(piece => piece.Kind == SettlementWallKind.Gate), $"seed {seed}");
                for (int turn = 0; turn < 360; turn += 90)
                {
                    float end = -LabyrinthSpace.SettlementHalfSide;
                    foreach (SettlementWallPiece piece in pieces.Where(piece => piece.Turn == turn && piece.Kind != SettlementWallKind.Corner))
                    {
                        Assert.AreEqual(end, piece.Offset - piece.Width / 2, 0.51f, $"seed {seed}, bok {turn}: szpara albo nakładka");
                        end = piece.Offset + piece.Width / 2;
                    }
                    Assert.AreEqual(LabyrinthSpace.SettlementHalfSide, end, 0.51f, $"seed {seed}, bok {turn}");
                }
            }
        }

        [Test]
        public void Gate_StandsAtPassageDrawnOnMap()
        {
            foreach (double angle in new double[] { 0, 20, 100, 180, 255 })
            {
                SettlementWallPiece gate = SettlementWallLayout.Gate(angle);
                Vector3 stands = gate.Rotation * new Vector3(gate.Offset, 0, -LabyrinthSpace.SettlementHalfSide);
                Assert.That(Vector3.Distance(LabyrinthSpace.ToWorld(MapGeometry.OnSettlement(angle)), stands), Is.LessThan(0.01f), $"{angle}");
            }
        }

        // ---------- bryły ----------

        [Test]
        public void Solids_FaceOutwards()
        {
            var mesh = new SolidMesh();
            Material material = Palette().KnownFloor;
            mesh.Block(material, new Vector3(-5, 0, 2), new Vector3(5, 0, 2), 4, 0, 6);
            mesh.Prism(material, new Vector3(0, 0, 2), 3, 0, 6, 6);
            Mesh built = mesh.ToMesh();
            Vector3[] vertices = built.vertices;
            int[] triangles = built.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 normal = Vector3.Cross(vertices[triangles[i + 1]] - a, vertices[triangles[i + 2]] - a);
                Assert.That(Vector3.Dot(normal, a - new Vector3(0, 3, 2)), Is.GreaterThan(0), $"trójkąt {i / 3}");
                Assert.That(Vector3.Dot(normal, built.normals[triangles[i]]), Is.GreaterThan(0), $"normalna {i / 3}");
            }
            Object.DestroyImmediate(built);
        }

        [Test]
        public void Zone_RoofOnlyOverUnknown()
        {
            GameState state = MakeState();
            LabyrinthPalette palette = Palette();
            Sector near = state.Labyrinth.Get(TestHelpers.Near);
            CollectionAssert.IsSubsetOf(MaterialsOf(state, near, ZoneLook.Unknown), palette.UnknownRoofs);
            CollectionAssert.IsSubsetOf(MaterialsOf(state, near, ZoneLook.Fitting), palette.FittingRoofs);
            near.State = SectorState.Mapped;
            List<Material> mapped = MaterialsOf(state, near, ZoneLook.Known);
            CollectionAssert.Contains(mapped, palette.KnownFloor);
            CollectionAssert.IsNotSubsetOf(mapped, palette.UnknownRoofs);
        }

        private static List<Material> MaterialsOf(GameState state, Sector sector, ZoneLook look)
        {
            var mesh = new SolidMesh();
            ZoneModel.Build(mesh, state.Labyrinth, sector, look, Palette());
            return mesh.Materials.ToList();
        }

        // Każda bryła zostaje w swojej strefie: nic nie wchodzi w osadę ani poza labirynt.
        [Test]
        public void Zone_StaysBetweenSettlementAndEdge()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed));
                foreach (Sector sector in labyrinth.All.Where(sector => !sector.IsBase))
                {
                    sector.State = SectorState.Mapped;
                    var mesh = new SolidMesh();
                    ZoneModel.Build(mesh, labyrinth, sector, ZoneLook.Known, Palette());
                    foreach (Vector3 vertex in mesh.Vertices)
                    {
                        Assert.That(new Vector2(vertex.x, vertex.z).magnitude, Is.LessThan(LabyrinthSpace.Radius + 3), $"seed {seed} {sector.Label}");
                        Assert.That(Mathf.Max(Mathf.Abs(vertex.x), Mathf.Abs(vertex.z)),
                            Is.GreaterThan(LabyrinthSpace.SettlementHalfSide - 0.01f), $"seed {seed} {sector.Label}");
                    }
                }
            }
        }

        // Ściany i przejścia stoją poza osadą, a przerwa w ścianie wypada dokładnie w miejscu przejścia.
        [Test]
        public void Walls_StayOutsideSettlementAndMatchPassages()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed));
                foreach (SectorPair passage in LabyrinthRules.Passages(labyrinth))
                {
                    if (labyrinth.Get(passage.First).IsBase)
                        continue;
                    RingWall wall = RingGeometry.SharedWall(labyrinth.Get(passage.First).Shape, labyrinth.Get(passage.Second).Shape).Value;
                    List<List<Vector2>> parts = MapGeometry.WithGap(MapGeometry.WallPoints(wall), 0.05f);
                    Vector2 gap = (parts[0][parts[0].Count - 1] + parts[1][0]) / 2;
                    Assert.That(Vector2.Distance(gap, MapGeometry.WallMiddle(wall)), Is.LessThan(0.005f), $"seed {seed}");
                    foreach (Vector2 point in parts[0])
                        Assert.That(Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)),
                            Is.GreaterThanOrEqualTo((float)RingGeometry.SettlementHalfSide - 0.0001f), $"seed {seed}");
                }
            }
        }

        [Test]
        public void Landmark_HasFreeSpaceAround()
        {
            const float basinRadius = 15;
            LabyrinthPalette palette = Palette();
            for (int seed = 1; seed <= 20; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed));
                foreach (Sector sector in labyrinth.All.Where(sector => !sector.IsBase && sector.Landmark != Landmark.None))
                {
                    sector.State = SectorState.Mapped;
                    var mesh = new SolidMesh();
                    ZoneModel.Build(mesh, labyrinth, sector, ZoneLook.Known, palette);
                    Vector3 center = ZoneModel.LandmarkPoint(sector.Shape);
                    Mesh built = mesh.ToMesh();
                    for (int i = 0; i < mesh.Materials.Count; i++)
                    {
                        if (!palette.Corridors.Contains(mesh.Materials[i]))
                            continue;
                        foreach (int index in built.GetTriangles(i))
                        {
                            Vector3 vertex = mesh.Vertices[index];
                            Assert.That(new Vector2(vertex.x - center.x, vertex.z - center.z).magnitude, Is.GreaterThan(basinRadius), $"seed {seed} {sector.Label}");
                        }
                    }
                    Object.DestroyImmediate(built);
                }
            }
        }

        [Test]
        public void Route_GoesThroughEveryPassageToTarget()
        {
            Labyrinth labyrinth = MakeState().Labyrinth;
            List<Vector2> points = LabyrinthRoute.Points(labyrinth, new[] { Sector.BaseId, TestHelpers.Near, TestHelpers.Beyond });
            Assert.IsTrue(MapGeometry.Contains(SectorShape.Settlement, points[0]));
            CollectionAssert.Contains(points, MapLines.PassagePoint(labyrinth, TestHelpers.Near, TestHelpers.Beyond));
            Assert.AreEqual(MapGeometry.LabelPoint(labyrinth.Get(TestHelpers.Beyond).Shape), points[points.Count - 1]);
        }

        // ---------- tabliczki, karta strefy i wybór ----------

        [Test]
        public void Pin_ShowsOnlyWhatIsKnown()
        {
            GameState state = MakeState();
            Sector near = state.Labyrinth.Get(TestHelpers.Near);
            near.Landmark = Landmark.Statue;
            ZonePin unknown = Pin(state, near);
            Assert.IsTrue(unknown.NameOnly);
            StringAssert.DoesNotContain("Posąg", unknown.Name);
            near.State = SectorState.Mapped;
            ZonePin mapped = Pin(state, near);
            Assert.AreEqual(ResourceType.Stone, mapped.Loot);
            StringAssert.Contains("40", mapped.Amount);
            StringAssert.Contains("Posąg", mapped.Name);
        }

        [Test]
        public void Pin_MarksZonesFittingClues()
        {
            GameState state = MakeState();
            Sector chamber = state.Labyrinth.Get(TestHelpers.Outer);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Ring, Sector.BaseId, 3, false));
            ZonePin fitting = Pin(state, chamber);
            StringAssert.Contains("?", fitting.Mark);
            StringAssert.Contains("Komora?", fitting.FullMark);
            Assert.AreEqual("", Pin(state, state.Labyrinth.Get(TestHelpers.Near)).Mark);
            chamber.State = SectorState.Mapped;
            StringAssert.Contains("Komora", Pin(state, chamber).Mark);
            StringAssert.DoesNotContain("?", Pin(state, chamber).Mark);
        }

        [Test]
        public void ZoneCard_ShowsRouteBeforePlanning()
        {
            GameState state = MakeState();
            state.Phase = Phase.Evening;
            Sector near = state.Labyrinth.Get(TestHelpers.Near);
            List<(string caption, string value)> rows = UiZoneCard.Rows(state, near);
            CollectionAssert.AreEqual(new[] { "Droga", "Czas misji", "Na osobę" }, rows.Select(row => row.caption));
            StringAssert.Contains("1 przejście", rows[0].value);
            Assert.AreEqual("Zaplanuj wyprawę", UiZoneCard.ButtonLabel(state, near));
            Assert.AreEqual("", UiZoneCard.Reason(state, near));
            Sector far = state.Labyrinth.Get(TestHelpers.Outer);
            Assert.IsEmpty(UiZoneCard.Rows(state, far), "nieznana droga");
            Assert.AreEqual("", UiZoneCard.ButtonLabel(state, far));
            Assert.IsNotEmpty(UiZoneCard.Reason(state, far));
        }

        [Test]
        public void Selection_IsClearedByNewGameAndNeverSettlement()
        {
            var holder = new GameObject("selection");
            var selection = holder.AddComponent<LabyrinthSelection>();
            GameState state = MakeState();
            selection.Render(state);
            selection.Toggle(TestHelpers.Near);
            selection.Render(state);
            Assert.AreEqual(TestHelpers.Near, selection.Target);
            selection.Toggle(TestHelpers.Near);
            Assert.IsNull(selection.SectorId, "drugie kliknięcie zdejmuje wybór");
            selection.Select(Sector.BaseId);
            Assert.IsNull(selection.SectorId);
            selection.Select(TestHelpers.Beyond);
            selection.Render(MakeState());
            Assert.IsNull(selection.Target);
            Object.DestroyImmediate(holder);
        }

        private static ZonePin Pin(GameState state, Sector sector)
        {
            return UiZonePins.Of(state, sector, SectorLocation.MechanismChamber, null);
        }
    }
}
