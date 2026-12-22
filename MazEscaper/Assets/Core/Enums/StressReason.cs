namespace Core
{
    /// <summary>
    /// Rola: skąd zmiana stresu osadnika (StressSystem). Kolejność: najpierw źródła, potem ulga.
    /// </summary>
    public enum StressReason
    {
        Shortage,
        DangerousNight,
        CompanionDeath,
        Panic,
        DayOff,
        Campfire
    }
}
