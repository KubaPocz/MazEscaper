using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: raport ekspedycji (GDD 3.6, 3.7): co odkryto i przyniesiono, ile było noclegów.
    /// LootStored może być mniejsze niż LootFound, gdy magazyn jest pełny (nadwyżka przepada).
    /// LootBonus: część LootFound ze zdarzeń (skrzynia), ponad zasób sektora. TurnedBack: misja przerwana.
    /// Lost: nikt z ekipy nie przeżył (zapasy i łup przepadają).
    /// PartIds: przyniesione części (z sektora, skrzyni i pułapek). WornOutItemIds: przedmioty z Expedition.Items bez użyć.
    /// Schematics: przyniesione schematy. DepositGain: o ile zmapowana strefa powiększyła złoże przy osadzie (surowiec: LootResource).
    /// </summary>
    public class ExpeditionResult
    {
        public bool Mapped { get; }
        public ResourceType LootResource { get; }
        public int LootFound { get; }
        public int LootStored { get; }
        public int Nights { get; }
        public int FoodReturned { get; }
        public int WaterReturned { get; }
        public int LootBonus { get; }
        public bool TurnedBack { get; }
        public bool Lost { get; }
        public bool FoundEscapeElement { get; }
        public bool Escaped { get; }
        public IReadOnlyList<string> PartIds { get; }
        public IReadOnlyList<int> WornOutItemIds { get; }
        public IReadOnlyList<Schematic> Schematics { get; }
        public int DepositGain { get; }

        public ExpeditionResult(bool mapped, ResourceType lootResource, int lootFound, int lootStored, int nights,
            int foodReturned, int waterReturned, int lootBonus = 0, bool turnedBack = false, bool lost = false,
            bool foundEscapeElement = false, bool escaped = false,
            IEnumerable<string> partIds = null, IEnumerable<int> wornOutItemIds = null,
            IEnumerable<Schematic> schematics = null, int depositGain = 0)
        {
            Mapped = mapped;
            DepositGain = depositGain;
            LootResource = lootResource;
            LootFound = lootFound;
            LootStored = lootStored;
            Nights = nights;
            FoodReturned = foodReturned;
            WaterReturned = waterReturned;
            LootBonus = lootBonus;
            TurnedBack = turnedBack;
            Lost = lost;
            FoundEscapeElement = foundEscapeElement;
            Escaped = escaped;
            PartIds = new List<string>(partIds ?? new string[0]);
            WornOutItemIds = new List<int>(wornOutItemIds ?? new int[0]);
            Schematics = new List<Schematic>(schematics ?? new Schematic[0]);
        }
    }
}
