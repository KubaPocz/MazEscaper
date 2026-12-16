namespace Core
{
    /// <summary>
    /// Rola: warunek, od którego zależy, czy wydarzenie trafia do losowania (GDD 4.9).
    /// Treść gry wybiera warunek z tej listy; jego logikę daje EventConditions (strategia IEventCondition).
    /// </summary>
    public enum EventCondition
    {
        None,
        FoodStorageNearlyFull,
        FoodSpoiledOrWaterMissing,
        LowMoraleOrShortage
    }
}
