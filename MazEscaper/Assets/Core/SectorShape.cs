using System;

namespace Core
{
    /// <summary>
    /// Rola: kształt sektora na okrągłej mapie (GDD 6.1): wycinek koła od kręgu InnerRing do OuterRing, od kąta StartAngle
    /// przez Sweep stopni zgodnie z ruchem wskazówek zegara. Kąty w pełnych stopniach, 0 to góra mapy.
    /// Osada to krąg 0. Niezmienny. Rachunki na kształtach: RingGeometry.
    /// </summary>
    public class SectorShape
    {
        public const int FullCircle = 360;
        public static readonly SectorShape Settlement = new SectorShape(0, 0, 0, FullCircle);

        public int InnerRing { get; }
        public int OuterRing { get; }
        public int StartAngle { get; }
        public int Sweep { get; }

        public SectorShape(int innerRing, int outerRing, int startAngle, int sweep)
        {
            if (innerRing < 0 || outerRing < innerRing || outerRing > RingGeometry.RingCount)
                throw new ArgumentOutOfRangeException(nameof(outerRing), $"Rings {innerRing}-{outerRing} are not on the map");
            if (sweep < 1 || sweep > FullCircle)
                throw new ArgumentOutOfRangeException(nameof(sweep), "Sweep must be between 1 and 360 degrees");
            InnerRing = innerRing;
            OuterRing = outerRing;
            StartAngle = RingGeometry.Normalize(startAngle);
            Sweep = sweep;
        }

        public int EndAngle
        {
            get { return RingGeometry.Normalize(StartAngle + Sweep); }
        }

        public double MidAngle
        {
            get { return (StartAngle + Sweep / 2.0) % FullCircle; }
        }

        public bool IsInRing(int ring)
        {
            return ring >= InnerRing && ring <= OuterRing;
        }
    }
}
