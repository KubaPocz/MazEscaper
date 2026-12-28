using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: geometria okrągłej mapy (GDD 6.1): promienie kręgów, wspólne ściany, pole i strony. Promień całej mapy to 1.
    /// Z tych samych liczb korzysta generator (gdzie może być przejście) i widok mapy (co narysować).
    /// Zmienia: nic (czyste funkcje).
    /// </summary>
    public static class RingGeometry
    {
        public const int RingCount = 3;
        // Połowa boku kwadratowej osady w środku mapy.
        public const double SettlementHalfSide = 0.165;
        // Krótsza ściana nie zmieści przejścia, więc takie sektory nie są sąsiadami.
        public const double MinWallLength = 0.13;

        private static readonly double[] OuterRadii = { SettlementHalfSide, 0.44, 0.71, 1.0 };

        public static double OuterRadius(int ring)
        {
            return OuterRadii[ring];
        }

        public static double InnerRadius(int ring)
        {
            return ring == 0 ? 0 : OuterRadii[ring - 1];
        }

        public static int Normalize(int angle)
        {
            return (angle % SectorShape.FullCircle + SectorShape.FullCircle) % SectorShape.FullCircle;
        }

        // Kąt od from do to krótszą stroną: dodatni zgodnie z ruchem wskazówek zegara, w zakresie (-180, 180].
        public static double Turn(double from, double to)
        {
            double turn = (to - from) % SectorShape.FullCircle;
            if (turn <= -180)
                return turn + SectorShape.FullCircle;
            return turn > 180 ? turn - SectorShape.FullCircle : turn;
        }

        public static double Area(SectorShape shape)
        {
            double inner = InnerRadius(shape.InnerRing);
            double outer = OuterRadius(shape.OuterRing);
            return shape.Sweep / 360.0 * Math.PI * (outer * outer - inner * inner);
        }

        // Wspólna ściana albo null. Osada styka się z całym pierwszym kręgiem.
        public static RingWall? SharedWall(SectorShape a, SectorShape b)
        {
            if (a.InnerRing > b.InnerRing)
                return SharedWall(b, a);
            if (a.InnerRing == 0)
                return b.InnerRing == 1 ? new RingWall(true, OuterRadius(0), b.StartAngle, b.StartAngle + b.Sweep) : (RingWall?)null;
            if (a.OuterRing + 1 == b.InnerRing)
                return SharedArc(a, b);

            int shared = Math.Min(a.OuterRing, b.OuterRing);
            if (shared < b.InnerRing)
                return null;
            if (a.EndAngle == b.StartAngle)
                return new RingWall(false, a.EndAngle, InnerRadius(b.InnerRing), OuterRadius(shared));
            return b.EndAngle == a.StartAngle
                ? new RingWall(false, b.EndAngle, InnerRadius(b.InnerRing), OuterRadius(shared)) : (RingWall?)null;
        }

        public static double WallLength(SectorShape a, SectorShape b)
        {
            return SharedWall(a, b)?.Length ?? 0;
        }

        // Dla każdego kształtu numery tych, z którymi ma ścianę dość długą na przejście, rosnąco.
        public static List<int>[] Walls(IReadOnlyList<SectorShape> shapes)
        {
            var walls = new List<int>[shapes.Count];
            for (int i = 0; i < shapes.Count; i++)
            {
                walls[i] = new List<int>();
                for (int j = 0; j < shapes.Count; j++)
                {
                    if (i != j && WallLength(shapes[i], shapes[j]) >= MinWallLength)
                        walls[i].Add(j);
                }
            }
            return walls;
        }

        // Łuk między sektorem a i leżącym nad nim b: wspólny odcinek kątów (sektory są węższe niż pół koła).
        private static RingWall? SharedArc(SectorShape a, SectorShape b)
        {
            for (int shift = -SectorShape.FullCircle; shift <= SectorShape.FullCircle; shift += SectorShape.FullCircle)
            {
                int start = Math.Max(a.StartAngle, b.StartAngle + shift);
                int end = Math.Min(a.StartAngle + a.Sweep, b.StartAngle + b.Sweep + shift);
                if (end > start)
                    return new RingWall(true, OuterRadius(a.OuterRing), start, end);
            }
            return null;
        }
    }
}
