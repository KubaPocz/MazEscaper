namespace Core
{
    /// <summary>
    /// Rola: kiedy wydarzenie w osadzie zachodzi po wylosowaniu (GDD 4.9).
    /// Announced: pogoda, zapowiadana rano i zachodząca następnego dnia (gracz może się przygotować).
    /// Immediate: zachodzi od razu tego ranka (warunkowe i niezapowiedziane).
    /// </summary>
    public enum EventTiming
    {
        Announced,
        Immediate
    }
}
