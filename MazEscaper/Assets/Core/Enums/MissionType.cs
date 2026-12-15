namespace Core
{
    /// <summary>
    /// Rola: rodzaj misji (GDD 3.1, prototyp: dwa pierwsze).
    /// Mapping: nieznany sektor staje się zmapowany. Gathering: zbieranie surowca w znanym sektorze
    /// (w Komorze mechanizmu także element ucieczki). Escape: marsz do otwartego Wyjścia (GDD 8.1).
    /// </summary>
    public enum MissionType
    {
        Mapping,
        Gathering,
        Escape
    }
}
