namespace Core
{
    /// <summary>
    /// Rola: co osada wie o sektorze labiryntu (GDD 6.1).
    /// Unknown: nic (widać tylko przejście do niego z sąsiada). Mapped: układ, przejścia, zagrożenie i surowiec.
    /// Explored: przeszukany przynajmniej raz (zbieranie).
    /// </summary>
    public enum SectorState
    {
        Unknown,
        Mapped,
        Explored
    }
}
