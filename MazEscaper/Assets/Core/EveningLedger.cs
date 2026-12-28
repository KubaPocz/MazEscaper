using System.Collections.Generic;

namespace Core
{
    /// <summary>Rola: jeden ruch w magazynie w czasie wieczoru. Amount ze znakiem: plus to przychód, minus to ubytek. Tylko dane.</summary>
    public readonly struct LedgerEntry
    {
        public ResourceType Resource { get; }
        public LedgerKind Kind { get; }
        // Stanowisko, czynność albo wydarzenie; null, gdy rodzaj wpisu wystarcza.
        public string SourceId { get; }
        public int Amount { get; }

        public LedgerEntry(ResourceType resource, LedgerKind kind, string sourceId, int amount)
        {
            Resource = resource;
            Kind = kind;
            SourceId = sourceId;
            Amount = amount;
        }
    }

    /// <summary>
    /// Rola: księga wieczoru: zapasy przed rozliczeniem i po nim oraz każdy ruch pomiędzy. Suma wpisów zawsze równa się różnicy zapasów.
    /// Tworzy: EveningPhaseSystem. Używane przez: raport wieczorny, zapis gry.
    /// </summary>
    public class EveningLedger
    {
        public static readonly ResourceType[] Resources = { ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone };

        private readonly Dictionary<ResourceType, int> before = new Dictionary<ResourceType, int>();
        private readonly List<LedgerEntry> entries = new List<LedgerEntry>();

        public IReadOnlyList<LedgerEntry> Entries => entries;

        public EveningLedger(Storehouse storehouse)
        {
            foreach (ResourceType resource in Resources)
                before[resource] = storehouse.Get(resource).CurrentAmount;
        }

        // Odtworzenie z zapisu: zapasy w kolejności Resources.
        public EveningLedger(IReadOnlyList<int> amountsBefore, IEnumerable<LedgerEntry> savedEntries)
        {
            for (int i = 0; i < Resources.Length; i++)
                before[Resources[i]] = i < amountsBefore.Count ? amountsBefore[i] : 0;
            entries.AddRange(savedEntries);
        }

        public int Before(ResourceType resource)
        {
            return before[resource];
        }

        public int After(ResourceType resource)
        {
            int amount = before[resource];
            foreach (LedgerEntry entry in EntriesOf(resource))
                amount += entry.Amount;
            return amount;
        }

        public List<LedgerEntry> EntriesOf(ResourceType resource)
        {
            return entries.FindAll(entry => entry.Resource == resource);
        }

        // Wpis zerowy nic nie mówi, więc go nie ma.
        public void Add(ResourceType resource, LedgerKind kind, int amount, string sourceId = null)
        {
            if (amount != 0)
                entries.Add(new LedgerEntry(resource, kind, sourceId, amount));
        }

        // Dopisuje to, o ile magazyn różni się od księgi: ruchy systemów, które same zmieniają zapasy (Warsztat, wyprawa).
        public void AddDifference(Storehouse storehouse, LedgerKind kind)
        {
            foreach (ResourceType resource in Resources)
                Add(resource, kind, storehouse.Get(resource).CurrentAmount - After(resource));
        }
    }
}
