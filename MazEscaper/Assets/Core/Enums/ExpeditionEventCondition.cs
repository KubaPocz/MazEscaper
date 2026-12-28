namespace Core
{
    /// <summary>
    /// Rola: kiedy zdarzenie losowe może trafić do wyprawy (GDD 7.4, "kiedy występuje").
    /// </summary>
    public enum ExpeditionEventCondition
    {
        Any,
        MappingMission,
        GatheringMission,
        // Każda misja, z której ekipa wraca do osady (znaleziska nie mają sensu w ucieczce).
        ReturningMission,
        EscapeMission
    }
}
