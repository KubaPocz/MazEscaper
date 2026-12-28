using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: co narysować na okrągłej mapie: ściany (gruba przy znanej strefie, z przerwą tam, gdzie jest przejście;
    /// cienka tam, gdzie nic nie wiadomo), mur osady z bramami, droga ekipy, zapowiedziane zamknięcie i obwódka wybranej strefy.
    /// Kolejność na liście to kolejność rysowania.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: LabyrinthMapView, World.LabyrinthModelView.
    /// </summary>
    public static class MapLines
    {
        private const float WallWidth = 6f;
        private const float FaintWidth = 2f;
        private const float RouteWidth = 4f;
        private const float RouteDash = 0.024f;
        private const float GapLength = 0.09f;
        // Najkrótsza ściana ma obok przejścia zostać widoczna.
        private const float GapMaxShare = 0.5f;
        // Droga omija napis w środku strefy.
        private const float LabelClearance = 0.075f;

        public static List<MapLine> Build(GameState state, int? selected, IReadOnlyList<int> route)
        {
            var lines = new List<MapLine>();
            AddWalls(lines, state.Labyrinth);
            AddSettlement(lines, state.Labyrinth);
            if (route != null)
                AddRoute(lines, state.Labyrinth, route);
            AddClosing(lines, state);
            if (selected.HasValue && state.Labyrinth.Get(selected.Value) is Sector sector)
                lines.Add(new MapLine(MapLineKind.Selection, MapGeometry.Outline(sector.Shape), WallWidth, UiColors.Primary, isClosed: true));
            return lines;
        }

        private static void AddWalls(List<MapLine> lines, Labyrinth labyrinth)
        {
            var strong = new List<MapLine>();
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.IsBase)
                    continue;
                foreach (Sector other in labyrinth.All)
                {
                    if (other.Id <= sector.Id || !(RingGeometry.SharedWall(sector.Shape, other.Shape) is RingWall wall))
                        continue;
                    if (!sector.IsKnown && !other.IsKnown)
                        lines.Add(new MapLine(MapLineKind.FaintWall, MapGeometry.WallPoints(wall), FaintWidth, UiColors.MapFaintWall));
                    else if (sector.HasPassage(other.Id))
                        AddWithGap(strong, MapGeometry.WallPoints(wall), UiColors.MapWall);
                    else
                        strong.Add(new MapLine(MapLineKind.Wall, MapGeometry.WallPoints(wall), WallWidth, UiColors.MapWall));
                }
                if (sector.Shape.OuterRing == RingGeometry.RingCount)
                {
                    List<Vector2> edge = MapGeometry.Arc(RingGeometry.OuterRadius(RingGeometry.RingCount), sector.Shape.StartAngle,
                        sector.Shape.StartAngle + sector.Shape.Sweep);
                    if (sector.IsKnown)
                        strong.Add(new MapLine(MapLineKind.Wall, edge, WallWidth, UiColors.MapWall));
                    else
                        lines.Add(new MapLine(MapLineKind.FaintWall, edge, FaintWidth, UiColors.MapFaintWall));
                }
            }
            lines.AddRange(strong);
        }

        private static void AddWithGap(List<MapLine> lines, List<Vector2> wall, Color color)
        {
            foreach (List<Vector2> part in MapGeometry.WithGap(wall, Gap(MapGeometry.Length(wall))))
                lines.Add(new MapLine(MapLineKind.Wall, part, WallWidth, color));
        }

        private static float Gap(float wallLength)
        {
            return Mathf.Min(GapLength, wallLength * GapMaxShare);
        }

        // Mur osady to kwadrat; brama stoi na wprost środka strefy, do której prowadzi.
        private static void AddSettlement(List<MapLine> lines, Labyrinth labyrinth)
        {
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.Shape.InnerRing != 1)
                    continue;
                // Bok osady należący do tej strefy, w dwóch połowach od bramy w stronę sąsiadów.
                foreach (double end in new double[] { sector.Shape.StartAngle, sector.Shape.StartAngle + sector.Shape.Sweep })
                {
                    List<Vector2> half = SettlementWall(sector.Shape.StartAngle + sector.Shape.Sweep / 2.0, end);
                    float gate = labyrinth.Base.HasPassage(sector.Id) ? GapLength / 2f : 0f;
                    lines.Add(new MapLine(MapLineKind.SettlementWall, MapGeometry.Part(half, gate, MapGeometry.Length(half)), WallWidth, UiColors.MapGate));
                }
            }
        }

        private static List<Vector2> SettlementWall(double from, double to)
        {
            const int steps = 60;
            var angles = new SortedSet<double> { from, to };
            // Rogi kwadratu dokładnie, reszta boku jest prosta.
            for (int corner = 45; corner < SectorShape.FullCircle * 2; corner += 90)
            {
                if (corner > System.Math.Min(from, to) && corner < System.Math.Max(from, to))
                    angles.Add(corner);
            }
            var points = new List<Vector2>(steps);
            foreach (double angle in angles)
                points.Add(MapGeometry.OnSettlement(angle));
            if (to < from)
                points.Reverse();
            return points;
        }

        // Od bramy osady przez kolejne przejścia do ściany celu, z przerwami na napisy.
        private static void AddRoute(List<MapLine> lines, Labyrinth labyrinth, IReadOnlyList<int> route)
        {
            for (int i = 1; i < route.Count - 1; i++)
            {
                Sector sector = labyrinth.Get(route[i]);
                Vector2 label = MapGeometry.LabelPoint(sector.Shape);
                AddRoutePart(lines, PassagePoint(labyrinth, route[i - 1], route[i]), label);
                AddRoutePart(lines, PassagePoint(labyrinth, route[i], route[i + 1]), label);
            }
        }

        private static void AddRoutePart(List<MapLine> lines, Vector2 passage, Vector2 label)
        {
            float length = Vector2.Distance(passage, label);
            if (length > LabelClearance)
                lines.Add(new MapLine(MapLineKind.Route, new[] { passage, Vector2.Lerp(passage, label, 1f - LabelClearance / length) }, RouteWidth,
                    UiColors.Primary, RouteDash));
        }

        private static void AddClosing(List<MapLine> lines, GameState state)
        {
            PassageClosing closing = state.NextClosing;
            if (closing == null || !LabyrinthRules.IsPassageVisible(state.Labyrinth, closing.Passage))
                return;
            Vector2 middle = PassagePoint(state.Labyrinth, closing.Passage.First, closing.Passage.Second);
            Vector2 along = PassageDirection(state.Labyrinth, closing.Passage);
            lines.Add(new MapLine(MapLineKind.Closing, new[] { middle - along * GapLength / 2f, middle + along * GapLength / 2f }, WallWidth * 1.7f, UiColors.Warning));
        }

        public static Vector2 PassagePoint(Labyrinth labyrinth, int a, int b)
        {
            Sector first = labyrinth.Get(System.Math.Min(a, b));
            Sector second = labyrinth.Get(System.Math.Max(a, b));
            return first.IsBase
                ? MapGeometry.OnSettlement(second.Shape.MidAngle)
                : MapGeometry.WallMiddle(RingGeometry.SharedWall(first.Shape, second.Shape).Value);
        }

        private static Vector2 PassageDirection(Labyrinth labyrinth, SectorPair passage)
        {
            Vector2 middle = PassagePoint(labyrinth, passage.First, passage.Second);
            if (labyrinth.Get(passage.First).IsBase)
                return Mathf.Abs(middle.x) > Mathf.Abs(middle.y) ? Vector2.up : Vector2.right;
            RingWall wall = RingGeometry.SharedWall(labyrinth.Get(passage.First).Shape, labyrinth.Get(passage.Second).Shape).Value;
            return wall.IsArc ? new Vector2(middle.y, -middle.x).normalized : middle.normalized;
        }
    }
}
