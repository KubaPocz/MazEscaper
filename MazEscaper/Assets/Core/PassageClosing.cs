namespace Core
{
    /// <summary>
    /// Rola: zamknięcie jednego przejścia labiryntu (GDD 6.4): które i którego dnia wieczorem. Zapowiedziane trzyma
    /// GameState.NextClosing, wykonane GameState.ClosedPassages. Tworzy PassageClosingSystem. Niezmienne.
    /// </summary>
    public class PassageClosing
    {
        public SectorPair Passage { get; }
        public int Day { get; }

        public PassageClosing(SectorPair passage, int day)
        {
            Passage = passage;
            Day = day;
        }
    }
}
