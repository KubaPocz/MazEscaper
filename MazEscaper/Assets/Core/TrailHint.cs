namespace Core
{
    /// <summary>
    /// Rola: wskazówka ze śladu w labiryncie (GDD 7.4): w sektorze Origin ekipa znalazła znaki prowadzące do celu
    /// etapu (Komora mechanizmu albo Wyjście). Kierunek i odległość liczy się z prawdziwego położenia celu
    /// (TrailRules), więc wskazówka zawsze jest prawdziwa. Zostaje w stanie gry, żeby gracz widział ją na mapie.
    /// </summary>
    public class TrailHint
    {
        public int Day { get; }
        public GridPosition Origin { get; }
        public SectorLocation Goal { get; }

        public TrailHint(int day, GridPosition origin, SectorLocation goal)
        {
            Day = day;
            Origin = origin;
            Goal = goal;
        }
    }
}
