namespace Core
{
    /// <summary>
    /// Rola: raport ekspedycji (GDD 3.6, 3.7): co odkryto i przyniesiono, czy był wypadek i nocleg.
    /// LootStored może być mniejsze niż LootFound, gdy magazyn jest pełny (nadwyżka przepada).
    /// </summary>
    public class ExpeditionResult
    {
        public bool Mapped { get; }
        public ResourceType LootResource { get; }
        public int LootFound { get; }
        public int LootStored { get; }
        public bool Accident { get; }
        public int Nights { get; }
        public int FoodReturned { get; }
        public int WaterReturned { get; }

        public ExpeditionResult(bool mapped, ResourceType lootResource, int lootFound, int lootStored, bool accident,
            int nights, int foodReturned, int waterReturned)
        {
            Mapped = mapped;
            LootResource = lootResource;
            LootFound = lootFound;
            LootStored = lootStored;
            Accident = accident;
            Nights = nights;
            FoodReturned = foodReturned;
            WaterReturned = waterReturned;
        }
    }
}
