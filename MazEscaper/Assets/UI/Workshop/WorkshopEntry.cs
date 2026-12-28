using System;

namespace UI
{
    public enum WorkshopTab
    {
        Make,
        Repair,
        Schematics
    }

    public enum WorkshopEntryKind
    {
        Item,
        Repair,
        ItemSchematic,
        PartSchematic
    }

    /// <summary>
    /// Rola: jeden wiersz listy w oknie Warsztatu: rodzaj i id przedmiotu albo części, a przy naprawie numer gotowej sztuki.
    /// Tylko dane. Tworzy: WorkshopCatalog. Używają: WorkshopDraft, WorkshopDetailsBuilder, WorkshopView.
    /// </summary>
    public readonly struct WorkshopEntry : IEquatable<WorkshopEntry>
    {
        public WorkshopEntryKind Kind { get; }
        public string Id { get; }
        // Naprawa: numer sztuki w magazynie osady.
        public int ItemId { get; }

        public WorkshopTab Tab
        {
            get { return Kind == WorkshopEntryKind.Item ? WorkshopTab.Make : Kind == WorkshopEntryKind.Repair ? WorkshopTab.Repair : WorkshopTab.Schematics; }
        }

        public WorkshopEntry(WorkshopEntryKind kind, string id, int itemId = 0)
        {
            Kind = kind;
            Id = id;
            ItemId = itemId;
        }

        public bool Equals(WorkshopEntry other)
        {
            return Kind == other.Kind && Id == other.Id && ItemId == other.ItemId;
        }

        public override bool Equals(object obj)
        {
            return obj is WorkshopEntry other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 397) ^ (Id != null ? Id.GetHashCode() : 0) ^ (ItemId * 7919);
        }
    }
}
