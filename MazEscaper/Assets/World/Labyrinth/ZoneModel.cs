using System;
using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;
using Random = System.Random;

namespace World
{
    /// <summary>
    /// Rola: wnętrze jednej strefy: nieznana jest pod dachem z płyt, zmapowana ma podłogę, korytarze i punkt orientacyjny.
    /// Korytarze są tylko dekoracją: losują się z kształtu strefy, więc po każdej przebudowie są te same.
    /// Zmienia: tylko podaną siatkę. Używane przez: LabyrinthModelView.
    /// </summary>
    public static class ZoneModel
    {
        private const float FloorHeight = -0.3f;
        private const float RoofHeight = LabyrinthWalls.Height * 0.8f;
        private const float RoofSpread = 1.5f;
        private const float RoofThickness = 8;
        private const float PlateDepth = 34;
        private const float PlateWidth = 38;
        // Pod płytami pierwszego kręgu: płyty są łukowe, a osada kwadratowa, więc przy jej rogach zostają szpary.
        private const float UnderRoofHeight = LabyrinthWalls.Height * 0.74f;
        private const double FirstPlateRadius = 0.2;

        private const float CorridorHeight = LabyrinthWalls.Height * 0.62f;
        private const float CorridorThickness = 4.2f;
        private const float CorridorWidth = 27;
        private const float CorridorBlock = 10;
        private const float CorridorSpread = 1.4f;
        private const float CorridorPiece = 30;
        private const double FirstCorridorRadius = 0.215;
        // Poprzeczki bliżej środka wchodziłyby w mur kwadratowej osady.
        private const double SettlementCornerRadius = 0.25;
        private const double RowWallChance = 0.66;
        private const double CrossWallChance = 0.45;
        // Tyle metrów wokół drogi ekipy zostaje bez korytarzy.
        private const float RouteClearance = 9;
        // Promień najszerszego punktu orientacyjnego (Źródło) i pół klocka korytarza.
        private const float LandmarkClearance = 22;

        // W pierwszym kręgu środek zajmuje tabliczka, więc punkt orientacyjny stoi z boku.
        private const double FirstRingLandmarkTurn = 26;

        public static void Build(SolidMesh mesh, Labyrinth labyrinth, Sector sector, ZoneLook look, LabyrinthPalette palette)
        {
            if (!sector.IsKnown)
            {
                AddRoof(mesh, sector.Shape, look == ZoneLook.Fitting ? palette.FittingRoofs : palette.UnknownRoofs);
                return;
            }
            AddSurface(mesh, look == ZoneLook.Found ? palette.FoundFloor : palette.KnownFloor, sector.Shape, FloorHeight);
            AddCorridors(mesh, labyrinth, sector, sector.Passages, palette.Corridors);
            if (sector.Landmark != Landmark.None)
                AddLandmark(mesh, sector, palette);
        }

        // Strefa, którą ekipa dopiero odkrywa: widać korytarze, ale nie to, dokąd jeszcze prowadzą ani co w niej jest.
        public static void BuildVisited(SolidMesh mesh, Labyrinth labyrinth, Sector sector, int entry, LabyrinthPalette palette)
        {
            AddSurface(mesh, palette.KnownFloor, sector.Shape, FloorHeight);
            AddCorridors(mesh, labyrinth, sector, new[] { entry }, palette.Corridors);
        }

        // Płaska powierzchnia całej strefy, w pasach po dwa stopnie.
        private static void AddSurface(SolidMesh mesh, Material material, SectorShape shape, float height)
        {
            double outer = RingGeometry.OuterRadius(shape.OuterRing);
            int steps = Math.Max(2, shape.Sweep / 2);
            for (int i = 0; i < steps; i++)
            {
                double from = shape.StartAngle + (double)shape.Sweep * i / steps;
                double to = shape.StartAngle + (double)shape.Sweep * (i + 1) / steps;
                mesh.Quad(material, LabyrinthSpace.ToWorld(InnerPoint(shape, from), height), At(outer, from, height),
                    At(outer, to, height), LabyrinthSpace.ToWorld(InnerPoint(shape, to), height), Vector3.up);
            }
        }

        private static Vector2 InnerPoint(SectorShape shape, double angle)
        {
            return shape.InnerRing > 1 ? MapGeometry.Point(RingGeometry.InnerRadius(shape.InnerRing), angle) : MapGeometry.OnSettlement(angle);
        }

        private static void AddRoof(SolidMesh mesh, SectorShape shape, Material[] materials)
        {
            Random random = RandomFor(shape);
            bool first = shape.InnerRing == 1;
            if (first)
                AddSurface(mesh, materials[0], shape, UnderRoofHeight);
            double inner = first ? FirstPlateRadius : RingGeometry.InnerRadius(shape.InnerRing);
            double depth = RingGeometry.OuterRadius(shape.OuterRing) - inner;
            int rows = Pieces(depth, PlateDepth);
            for (int row = 0; row < rows; row++)
            {
                double from = inner + depth * row / rows;
                double to = inner + depth * (row + 1) / rows;
                int plates = Pieces(shape.Sweep * Math.PI / 180 * to, PlateWidth);
                for (int plate = 0; plate < plates; plate++)
                {
                    double start = shape.StartAngle + (double)shape.Sweep * plate / plates;
                    double end = shape.StartAngle + (double)shape.Sweep * (plate + 1) / plates;
                    float top = RoofHeight + RoofSpread * ((float)random.NextDouble() * 2 - 1);
                    AddPlate(mesh, materials[random.Next(materials.Length)], from, to, start, end, top);
                }
            }
        }

        // Płyta dachu między dwoma promieniami i kątami.
        private static void AddPlate(SolidMesh mesh, Material material, double inner, double outer, double from, double to, float top)
        {
            int steps = Math.Max(1, (int)Math.Ceiling((to - from) / 2));
            for (int i = 0; i < steps; i++)
            {
                double start = from + (to - from) * i / steps;
                double end = from + (to - from) * (i + 1) / steps;
                Vector3 outward = LabyrinthSpace.ToWorld(MapGeometry.Point(1, (start + end) / 2));
                Vector3 along = new Vector3(-outward.z, 0, outward.x);
                mesh.Box(material, new[] { At(inner, start), At(outer, start), At(outer, end), At(inner, end) },
                    new[] { SideOf(start, end, along), outward, SideOf(end, start, along), -outward }, top - RoofThickness, top);
            }
        }

        // Kierunek bocznej ściany płyty: od drugiego brzegu na zewnątrz.
        private static Vector3 SideOf(double edge, double other, Vector3 along)
        {
            Vector3 away = At(1, edge) - At(1, other);
            return Vector3.Dot(away, along) > 0 ? along : -along;
        }

        // Kręgi z przerwami i poprzeczki między nimi.
        private static void AddCorridors(SolidMesh mesh, Labyrinth labyrinth, Sector sector, IEnumerable<int> passages, Material[] materials)
        {
            SectorShape shape = sector.Shape;
            Random random = RandomFor(shape);
            List<(Vector3 from, Vector3 to)> routes = Routes(labyrinth, sector, passages);
            Vector3? landmark = sector.Landmark != Landmark.None ? LandmarkPoint(shape) : (Vector3?)null;
            bool IsFree(Vector3 point) => !routes.Exists(route => DistanceTo(route, point) < RouteClearance)
                && !(landmark.HasValue && Vector3.Distance(landmark.Value, point) < LandmarkClearance);
            bool first = shape.InnerRing == 1;
            double inner = first ? FirstCorridorRadius : RingGeometry.InnerRadius(shape.InnerRing);
            double outer = RingGeometry.OuterRadius(shape.OuterRing);
            int rows = Math.Max(1, (int)Math.Round((outer - inner) * LabyrinthSpace.Radius / CorridorWidth) - 1);
            double step = (outer - inner) / (rows + 1);
            for (int row = 1; row <= rows; row++)
            {
                double radius = inner + step * row;
                int pieces = Pieces(shape.Sweep * Math.PI / 180 * radius, CorridorPiece);
                for (int piece = 0; piece < pieces; piece++)
                {
                    double from = shape.StartAngle + (double)shape.Sweep * piece / pieces;
                    double to = shape.StartAngle + (double)shape.Sweep * (piece + 1) / pieces;
                    if (random.NextDouble() < RowWallChance)
                        AddCorridor(mesh, MapGeometry.Arc(radius, from, to), materials, random, IsFree);
                    if (piece == 0 || random.NextDouble() >= CrossWallChance)
                        continue;
                    double other = radius + step * (random.Next(2) * 2 - 1);
                    if (!first || Math.Min(radius, other) >= SettlementCornerRadius)
                        AddCorridor(mesh, new[] { MapGeometry.Point(radius, from), MapGeometry.Point(other, from) }, materials, random, IsFree);
                }
            }
        }

        private static void AddCorridor(SolidMesh mesh, IReadOnlyList<Vector2> points, Material[] materials, Random random,
            Func<Vector3, bool> isFree)
        {
            foreach ((Vector3 from, Vector3 to) in LabyrinthWalls.Blocks(points, CorridorBlock))
            {
                // Losowanie przed sprawdzeniem drogi: zamknięte przejście nie przestawia reszty korytarzy.
                Material material = materials[random.Next(materials.Length)];
                float height = CorridorHeight + CorridorSpread * ((float)random.NextDouble() * 2 - 1);
                if (isFree((from + to) / 2))
                    mesh.Block(material, from, to, CorridorThickness, 0, height);
            }
        }

        // Od każdego przejścia strefy do jej środka: tędy chodzą ekipy.
        private static List<(Vector3 from, Vector3 to)> Routes(Labyrinth labyrinth, Sector sector, IEnumerable<int> passages)
        {
            var routes = new List<(Vector3, Vector3)>();
            Vector3 center = LabyrinthSpace.ToWorld(MapGeometry.LabelPoint(sector.Shape));
            foreach (int neighbor in passages)
                routes.Add((LabyrinthSpace.ToWorld(MapLines.PassagePoint(labyrinth, sector.Id, neighbor)), center));
            return routes;
        }

        private static float DistanceTo((Vector3 from, Vector3 to) route, Vector3 point)
        {
            Vector3 along = route.to - route.from;
            float part = Mathf.Clamp01(Vector3.Dot(point - route.from, along) / along.sqrMagnitude);
            return Vector3.Distance(point, route.from + along * part);
        }

        private static void AddLandmark(SolidMesh mesh, Sector sector, LabyrinthPalette palette)
        {
            Vector3 center = LandmarkPoint(sector.Shape);
            Material[] stone = palette.LandmarkStone;
            if (sector.Landmark == Landmark.Spring)
            {
                mesh.Prism(stone[0], center, 15, 0, 5, 10);
                mesh.Prism(palette.Water, center, 12, 5, 5.4f, 10);
                mesh.Prism(stone[1 % stone.Length], center, 3, 5, 15, 6);
                return;
            }
            mesh.Prism(stone[0], center, 9, 0, 7, 6);
            mesh.Prism(stone[1 % stone.Length], center, 4.5f, 7, 30, 6);
            mesh.Prism(stone[2 % stone.Length], center, 6, 30, 38, 6);
        }

        /// <summary>Gdzie w strefie stoi punkt orientacyjny.</summary>
        public static Vector3 LandmarkPoint(SectorShape shape)
        {
            double radius = (RingGeometry.InnerRadius(shape.InnerRing) + RingGeometry.OuterRadius(shape.OuterRing)) / 2;
            double turn = shape.InnerRing == 1 ? Math.Min(FirstRingLandmarkTurn, shape.Sweep / 3.0) : 0;
            return At(radius, shape.MidAngle + turn);
        }

        private static int Pieces(double mapLength, float pieceLength)
        {
            return Math.Max(2, (int)Math.Round(mapLength * LabyrinthSpace.Radius / pieceLength));
        }

        private static Vector3 At(double radius, double angle, float height = 0)
        {
            return LabyrinthSpace.ToWorld(MapGeometry.Point(radius, angle), height);
        }

        private static Random RandomFor(SectorShape shape)
        {
            return new Random((shape.InnerRing * 7 + shape.OuterRing) * 361 + shape.StartAngle);
        }
    }
}
