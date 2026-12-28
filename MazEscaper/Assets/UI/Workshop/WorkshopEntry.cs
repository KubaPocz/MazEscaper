using System;

namespace UI
{
    public enum WorkshopEntryKind
    {
        Part,
        Item,
        ItemSchematic,
        PartSchematic
    }

    /// <summary>
    /// Rola: jedna ikona w oknie Warsztatu, czyli rodzaj i id części albo przedmiotu, którego dotyczy. Tylko dane.
    /// Tworzy: WorkshopCatalog. Używają: WorkshopView, UiWorkshopText.
    /// </summary>
    public readonly struct WorkshopEntry : IEquatable<WorkshopEntry>
    {
        public WorkshopEntryKind Kind { get; }
        public string Id { get; }

        public bool IsSchematic
        {
            get { return Kind == WorkshopEntryKind.ItemSchematic || Kind == WorkshopEntryKind.PartSchematic; }
        }

        public WorkshopEntry(WorkshopEntryKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public bool Equals(WorkshopEntry other)
        {
            return Kind == other.Kind && Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return obj is WorkshopEntry other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 397) ^ (Id != null ? Id.GetHashCode() : 0);
        }
    }
}
