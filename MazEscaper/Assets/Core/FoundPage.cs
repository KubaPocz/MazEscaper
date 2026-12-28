namespace Core
{
    /// <summary>
    /// Rola: znaleziona kartka: przy którym punkcie, którego dnia, jaką dała wskazówkę (null = nic nowego)
    /// i ile stref pasowało do niej przed i po. Czytana tylko do pokazania; IsRead zmienia ReadPageCommand.
    /// </summary>
    public class FoundPage
    {
        public Landmark Landmark { get; }
        public int Day { get; }
        public Clue Clue { get; }
        public int CandidatesBefore { get; }
        public int CandidatesAfter { get; }
        public bool IsRead { get; set; }

        public FoundPage(Landmark landmark, int day, Clue clue, int candidatesBefore, int candidatesAfter, bool isRead = false)
        {
            Landmark = landmark;
            Day = day;
            Clue = clue;
            CandidatesBefore = candidatesBefore;
            CandidatesAfter = candidatesAfter;
            IsRead = isRead;
        }
    }
}
