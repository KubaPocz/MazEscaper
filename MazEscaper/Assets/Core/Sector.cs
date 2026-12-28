using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: jeden sektor labiryntu (GDD 6.1): stan wiedzy, zagrożenie, surowiec do zebrania, przejścia.
    /// Zagrożenie i rodzaj surowca są stałe od wygenerowania; gracz poznaje je po zmapowaniu.
    /// Zmienia: State, IsScouted, LootRemaining i PartIds tylko ExpeditionSystem; przejścia tylko Labyrinth.Connect.
    /// </summary>
    public class Sector
    {
        private readonly HashSet<Direction> passages = new HashSet<Direction>();

        public GridPosition Position { get; }
        public bool IsBase { get; }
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

        public string Label
        {
            get { return Position.Label; }
        }

        public bool IsKnown
        {
            get { return State != SectorState.Unknown; }
        }

        public IReadOnlyCollection<Direction> Passages
        {
            get { return passages; }
        }

        public Sector(GridPosition position, bool isBase, ThreatLevel threat, ResourceType lootResource, int lootRemaining,
            SectorState state = SectorState.Unknown)
        {
            if (lootRemaining < 0)
                throw new ArgumentOutOfRangeException(nameof(lootRemaining), "Loot cannot be negative");
            Position = position;
            IsBase = isBase;
            Threat = threat;
            LootResource = lootResource;
            LootRemaining = isBase ? 0 : lootRemaining;
            State = isBase ? SectorState.Explored : state;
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

        public bool HasPassage(Direction direction)
        {
            return passages.Contains(direction);
        }

        internal void AddPassage(Direction direction)
        {
            passages.Add(direction);
        }
    }
}
