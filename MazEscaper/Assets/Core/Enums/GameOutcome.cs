namespace Core
{
    /// <summary>
    /// Rola: wynik rozgrywki (GDD 1.6). Escaped: wyprawa dotarła do otwartego Wyjścia.
    /// AllDead: nikt nie przeżył. LabyrinthClosed: licznik zamykania doszedł do zera.
    /// </summary>
    public enum GameOutcome
    {
        InProgress,
        Escaped,
        AllDead,
        LabyrinthClosed
    }
}
