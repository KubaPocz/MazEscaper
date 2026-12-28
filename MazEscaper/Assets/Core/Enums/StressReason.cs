namespace Core
{
    /// <summary>
    /// Rola: skąd zmiana stresu osadnika (StressSystem). Kolejność: najpierw źródła, potem ulga.
    /// </summary>
    public enum StressReason
    {
        Shortage,
        LabyrinthDay,
        LabyrinthNight,
        DangerousNight,
        LabyrinthEvent,
        CompanionDeath,
        QuietNight,
        DayOff,
        Campfire,
        Talk,
        ModestPortion,
        LavishPortion,
        WishFulfilled
    }
}
