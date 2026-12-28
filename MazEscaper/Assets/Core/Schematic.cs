using System;

namespace Core
{
    /// <summary>
    /// Rola: schemat ze Skrytki rzemieślnika (GDD 4.10, 7.4): rodzaj i id przedmiotu albo części. Tylko dane, porównywane wartością.
    /// Losuje je SchematicSystem, zna osada (GameState.Schematics), a co dają, mówi WorkshopRules.
    /// </summary>
    public sealed class Schematic : IEquatable<Schematic>
    {
        public SchematicKind Kind { get; }
        public string Id { get; }

        public Schematic(SchematicKind kind, string id)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Schemat musi wskazywać przedmiot albo część.");
            Kind = kind;
            Id = id;
        }

        public bool Equals(Schematic other)
        {
            return other != null && Kind == other.Kind && Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Schematic);
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode() * 2 + (int)Kind;
        }
    }
}
