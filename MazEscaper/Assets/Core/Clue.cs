namespace Core
{
    /// <summary>
    /// Rola: jedna wskazówka o położeniu celu (Komora mechanizmu albo Wyjście): ograniczenie, które prawdziwe położenie
    /// zawsze spełnia (tworzy ją ClueRules z labiryntu). Gracz widzi ją do znalezienia celu, a mapa zaznacza
    /// sektory zgodne ze wszystkimi. Niezmienna.
    /// </summary>
    public class Clue
    {
        public int Day { get; }
        public SectorLocation Goal { get; }
        public ClueKind Kind { get; }
        // Skąd się mierzy: baza albo sektor z punktem orientacyjnym (przy Border bez znaczenia: baza).
        public GridPosition Reference { get; }
        public int Value { get; }
        // Ze zmapowanego punktu orientacyjnego (raport wieczorny); w przeciwnym razie ze zdarzenia Ślad.
        public bool FromLandmark { get; }

        public Clue(int day, SectorLocation goal, ClueKind kind, GridPosition reference, int value, bool fromLandmark)
        {
            Day = day;
            Goal = goal;
            Kind = kind;
            Reference = reference;
            Value = value;
            FromLandmark = fromLandmark;
        }
    }
}
