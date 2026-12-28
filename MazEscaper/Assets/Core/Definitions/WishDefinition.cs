using System;

namespace Core
{
    /// <summary>
    /// Rola: pragnienie osadnika (GDD 5.10): co ma się stać (Kind) i ile razy (Count).
    /// Tylko dane. Tworzy: GameContent. Używają: WishSystem, WishRules, widoki.
    /// </summary>
    public class WishDefinition
    {
        // W to miejsce nazwy i opisu wchodzi wylosowany punkt orientacyjny (WishWords).
        public const string LandmarkPlaceholder = "{landmark}";

        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public WishKind Kind { get; }
        public int Count { get; }

        public WishDefinition(string id, string name, string description, WishKind kind, int count = 1)
        {
            if (count < 1)
                throw new ArgumentException($"Pragnienie '{id}': liczba musi byc dodatnia.");
            Id = id;
            Name = name;
            Description = description;
            Kind = kind;
            Count = count;
        }
    }
}
