namespace Core
{
    /// <summary>
    /// Rola: raport ekspedycji (GDD 3.6, 3.7): co odkryto i przyniesiono, czy był wypadek i nocleg.
    /// LootStored może być mniejsze niż LootFound, gdy magazyn jest pełny (nadwyżka przepada).
    /// LootBonus: część LootFound ze zdarzeń (skrzynia), ponad zasób sektora. TurnedBack: misja przerwana.
    /// Lost: nikt z ekipy nie przeżył (zapasy i łup przepadają).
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
        public int LootBonus { get; }
        public bool TurnedBack { get; }
        public bool Lost { get; }
        public bool FoundEscapeElement { get; }
        public bool Escaped { get; }

        public ExpeditionResult(bool mapped, ResourceType lootResource, int lootFound, int lootStored, bool accident,
            int nights, int foodReturned, int waterReturned, int lootBonus = 0, bool turnedBack = false, bool lost = false,
            bool foundEscapeElement = false, bool escaped = false)
        {
            Mapped = mapped;
            LootResource = lootResource;
            LootFound = lootFound;
            LootStored = lootStored;
            Accident = accident;
            Nights = nights;
            FoodReturned = foodReturned;
            WaterReturned = waterReturned;
            LootBonus = lootBonus;
            TurnedBack = turnedBack;
            Lost = lost;
            FoundEscapeElement = foundEscapeElement;
            Escaped = escaped;
        }
    }
}
