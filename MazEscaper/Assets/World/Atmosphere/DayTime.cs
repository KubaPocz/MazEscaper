using System;

namespace World
{
    /// <summary>
    /// Rola: pora, którą widać w osadzie. Inna niż faza gry (Phase): poranek trwa do położenia pierwszej kości,
    /// Escaped to świt ucieczki, bez mgieł, które zasłaniałyby osadników, a Trapped to noc po przegranej. Flagi, bo efekt może należeć do kilku pór.
    /// </summary>
    [Flags]
    public enum DayTime
    {
        Morning = 1,
        Day = 2,
        Evening = 4,
        Trapped = 8,
        Escaped = 16,
        Any = Morning | Day | Evening | Trapped | Escaped
    }
}
