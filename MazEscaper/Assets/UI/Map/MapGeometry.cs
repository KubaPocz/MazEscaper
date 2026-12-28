using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: kształty z RingGeometry zamienione na punkty na płaszczyźnie: środek osady to (0, 0), promień mapy to 1,
    /// kąt 0 to góra, dalej zgodnie z ruchem zegara.
    /// Zmienia: nic (czyste funkcje). Używane przez: MapLines, SectorGraphic, LabyrinthMapView.
    /// </summary>
    public static class MapGeometry
    {
        // Krok łuku w stopniach: na promieniu 420 px odcinek ma ok. 15 px, więc łuk wygląda gładko.
        private const double ArcStep = 2;
        // Środek napisu w pierwszym kręgu: dalej od kwadratu osady niż połowa kręgu.
        private const double FirstRingLabelRadius = 0.345;

        public static Vector2 Point(double radius, double angle)
        {
            double radians = angle * Math.PI / 180;
            return new Vector2((float)(radius * Math.Sin(radians)), (float)(radius * Math.Cos(radians)));
        }

        // Punkt na brzegu kwadratowej osady w tym kierunku.
        public static Vector2 OnSettlement(double angle)
        {
            Vector2 direction = Point(1, angle);
            float side = Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            return direction * ((float)RingGeometry.SettlementHalfSide / side);
        }

        public static List<Vector2> Arc(double radius, double from, double to)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(to - from) / ArcStep));
            var points = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
                points.Add(Point(radius, from + (to - from) * i / steps));
            return points;
        }

        public static List<Vector2> Outline(SectorShape shape)
        {
            double from = shape.StartAngle;
            double to = shape.StartAngle + shape.Sweep;
            List<Vector2> points = Arc(RingGeometry.OuterRadius(shape.OuterRing), from, to);
            if (shape.InnerRing > 1)
                points.AddRange(Arc(RingGeometry.InnerRadius(shape.InnerRing), to, from));
            else
                points.AddRange(SettlementSide(from, to));
            return points;
        }

        public static List<Vector2> WallPoints(RingWall wall)
        {
            if (wall.IsArc)
                return Arc(wall.At, wall.From, wall.To);
            // Pierwszy krąg zaczyna się na brzegu kwadratowej osady, a nie na okręgu: przy jej rogach ściana jest krótsza.
            bool fromSettlement = wall.From <= RingGeometry.SettlementHalfSide;
            return new List<Vector2> { fromSettlement ? OnSettlement(wall.At) : Point(wall.From, wall.At), Point(wall.To, wall.At) };
        }

        // Środek ściany: tu jest przejście.
        public static Vector2 WallMiddle(RingWall wall)
        {
            if (wall.IsArc)
                return Point(wall.At, (wall.From + wall.To) / 2);
            List<Vector2> ends = WallPoints(wall);
            return (ends[0] + ends[1]) / 2;
        }

        public static Vector2 LabelPoint(SectorShape shape)
        {
            if (shape.InnerRing == 0)
                return Vector2.zero;
            double radius = shape.InnerRing == 1 ? FirstRingLabelRadius
                : (RingGeometry.InnerRadius(shape.InnerRing) + RingGeometry.OuterRadius(shape.OuterRing)) / 2;
            return Point(radius, shape.MidAngle);
        }

        // Czy punkt (promień mapy = 1) leży w strefie.
        public static bool Contains(SectorShape shape, Vector2 point)
        {
            float half = (float)RingGeometry.SettlementHalfSide;
            bool inSettlement = Mathf.Abs(point.x) <= half && Mathf.Abs(point.y) <= half;
            if (shape.InnerRing == 0 || inSettlement)
                return shape.InnerRing == 0 && inSettlement;
            double radius = point.magnitude;
            if (radius > RingGeometry.OuterRadius(shape.OuterRing) || shape.InnerRing > 1 && radius < RingGeometry.InnerRadius(shape.InnerRing))
                return false;
            double angle = Math.Atan2(point.x, point.y) * 180 / Math.PI;
            double fromStart = ((angle - shape.StartAngle) % SectorShape.FullCircle + SectorShape.FullCircle) % SectorShape.FullCircle;
            return fromStart <= shape.Sweep;
        }

        // Dzieli łamaną na dwie, zostawiając przerwę tej długości wokół połowy.
        public static List<List<Vector2>> WithGap(IReadOnlyList<Vector2> points, float gap)
        {
            float length = Length(points);
            float start = Mathf.Max(0f, (length - gap) / 2f);
            return new List<List<Vector2>> { Part(points, 0f, start), Part(points, length - start, length) };
        }

        public static float Length(IReadOnlyList<Vector2> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++)
                length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }

        // Fragment łamanej między odległościami from i to od jej początku.
        public static List<Vector2> Part(IReadOnlyList<Vector2> points, float from, float to)
        {
            var part = new List<Vector2>();
            float passed = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                float length = Vector2.Distance(points[i - 1], points[i]);
                float start = Mathf.Max(from, passed);
                float end = Mathf.Min(to, passed + length);
                if (length > 0f && end > start)
                {
                    if (part.Count == 0)
                        part.Add(Vector2.Lerp(points[i - 1], points[i], (start - passed) / length));
                    part.Add(Vector2.Lerp(points[i - 1], points[i], (end - passed) / length));
                }
                passed += length;
            }
            return part;
        }

        // Bok osady widziany ze strefy pierwszego kręgu, od kąta to do from, z rogami kwadratu po drodze.
        private static List<Vector2> SettlementSide(double from, double to)
        {
            var points = new List<Vector2> { OnSettlement(to) };
            for (int corner = 45 + 360 * 2; corner > -360; corner -= 90)
            {
                if (corner < to && corner > from)
                    points.Add(OnSettlement(corner));
            }
            points.Add(OnSettlement(from));
            return points;
        }
    }
}
