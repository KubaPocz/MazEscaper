using System;

namespace World
{
    /// <summary>
    /// Rola: prędkość każdego sposobu chodzenia (jednostki na sekundę), zmierzona na animacjach dla postaci w skali 1.
    /// Używane przez: SettlerFigure.
    /// </summary>
    public static class SettlerGaits
    {
        public static float Speed(SettlerGait gait)
        {
            switch (gait)
            {
                case SettlerGait.WalkNormal: return 1f;
                case SettlerGait.WalkLight: return 0.94f;
                case SettlerGait.WalkTired: return 0.5f;
                case SettlerGait.WalkHurt: return 0.46f;
                default: throw new ArgumentOutOfRangeException(nameof(gait), gait, null);
            }
        }
    }
}
