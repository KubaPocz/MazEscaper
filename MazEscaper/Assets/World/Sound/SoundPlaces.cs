using System;

namespace World
{
    /// <summary>Gdzie słychać dźwięk w tle: nad osadą, nad labiryntem albo wszędzie.</summary>
    [Flags]
    public enum SoundPlaces
    {
        Settlement = 1,
        Labyrinth = 2,
        Everywhere = Settlement | Labyrinth
    }
}
