using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: jeden sektor labiryntu (GDD 6.1, w grze "strefa"): kształt, stan wiedzy, zagrożenie, surowiec do zebrania, przejścia.
    /// Zagrożenie i rodzaj surowca są stałe od wygenerowania; gracz poznaje je po zmapowaniu.
    /// Zmienia: State, IsScouted, LootRemaining i PartIds tylko ExpeditionSystem; przejścia tylko Labyrinth.Connect i Disconnect.
    /// </summary>
    public class Sector
    {
        // Osada: zawsze ten sam numer.
        public const int BaseId = 0;

        private readonly SortedSet<int> passages = new SortedSet<int>();

        public int Id { get; }
        // Nazwa dla gracza: krąg i litera zgodnie z ruchem zegara, np. "3A".
        public string Label { get; }
        public SectorShape Shape { get; }
        // Duży sektor (GDD 6.1): więcej łupu i jedno zagrożenie więcej.
        public bool IsLarge { get; }
        public ThreatLevel Threat { get; }
        public ResourceType LootResource { get; }
        public int LootRemaining { get; set; }
        public SectorState State { get; set; }
        // Części do zabrania (id rodzajów), gdy LootResource to Parts; LootRemaining to wtedy ich liczba. Rozkłada PartSystem.
        public List<string> PartIds { get; } = new List<string>();
        // Łup widać mimo braku mapy (Luneta obejrzała sektor z sąsiedniego).
        public bool IsScouted { get; set; }
        // Lokacja fabularna (ustawia generator) i czy Komora ma jeszcze element ucieczki.
        public SectorLocation Location { get; set; }
        public bool HasEscapeElement { get; set; }
        // Punkt orientacyjny (ustawia generator); gracz widzi go po zmapowaniu.
        public Landmark Landmark { get; set; }

        // Zapowiedziane zdarzenia (id): spotkają każdą ekipę idącą do tego sektora. Losuje HazardSystem.
        public List<string> HazardIds { get; } = new List<string>();

        public bool IsBase
        {
            get { return Id == BaseId; }
        }

        public bool IsKnown
        {
            get { return State != SectorState.Unknown; }
        }

        // Numery sektorów za otwartymi przejściami, rosnąco.
        public IReadOnlyCollection<int> Passages
        {
            get { return passages; }
        }

        public Sector(int id, string label, SectorShape shape, ThreatLevel threat, ResourceType lootResource, int lootRemaining,
            SectorState state = SectorState.Unknown, bool isLarge = false)
        {
            if (lootRemaining < 0)
                throw new ArgumentOutOfRangeException(nameof(lootRemaining), "Loot cannot be negative");
            Id = id;
            Label = label;
            Shape = shape ?? throw new ArgumentNullException(nameof(shape));
            IsLarge = isLarge;
            Threat = threat;
            LootResource = lootResource;
            LootRemaining = IsBase ? 0 : lootRemaining;
            State = IsBase ? SectorState.Explored : state;
        }

        public static Sector Settlement()
        {
            return new Sector(BaseId, "Osada", SectorShape.Settlement, ThreatLevel.Low, ResourceType.Food, 0);
        }

        public void SetParts(IEnumerable<string> partIds)
        {
            PartIds.Clear();
            PartIds.AddRange(partIds);
            LootRemaining = PartIds.Count;
        }

        // Zabiera najwyżej count części (od pierwszej) i zwraca, jakie.
        public List<string> TakeParts(int count)
        {
            List<string> taken = PartIds.GetRange(0, Math.Min(count, PartIds.Count));
            PartIds.RemoveRange(0, taken.Count);
            LootRemaining = PartIds.Count;
            return taken;
        }

        public bool HasPassage(int sectorId)
        {
            return passages.Contains(sectorId);
        }

        internal void AddPassage(int sectorId)
        {
            passages.Add(sectorId);
        }

        internal void RemovePassage(int sectorId)
        {
            passages.Remove(sectorId);
        }
    }
}
