using System;

namespace Core
{
    /// <summary>
    /// Rola: przedmiot z warsztatu zabierany na wyprawę (prototyp 2.0, Etap 4), na jedną wyprawę.
    /// ExtraTime: dodatkowy czas misji (Latarka). UsedInEvents: rozwiązuje jedno zdarzenie w labiryncie (Lina, Latarka);
    /// Lina zużywa się dopiero wtedy, a nieużyta wraca do osady (ComesBackUnused).
    /// LootPercent: więcej łupu z przeszukania, w granicach zasobu sektora (Plecak: 50 = +50%).
    /// Tylko dane. Koszt wytworzenia ma czynność Warsztat (ActionDefinition). Używają: EquipmentRules, widoki.
    /// </summary>
    public class EquipmentDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public int ExtraTime { get; }
        public bool UsedInEvents { get; }
        public int LootPercent { get; }

        // Nieużyty przedmiot wraca do osady tylko wtedy, gdy jego jedyne działanie to rozwiązanie zdarzenia (Lina).
        // Latarka świeci całą drogę, więc zużywa się zawsze.
        public bool ComesBackUnused
        {
            get { return UsedInEvents && ExtraTime == 0 && LootPercent == 0; }
        }

        public EquipmentDefinition(string id, string name, int extraTime = 0, int lootPercent = 0, bool usedInEvents = false)
        {
            if (extraTime < 0 || lootPercent < 0)
                throw new ArgumentException($"Wyposazenie '{id}': premia nie moze byc ujemna.");
            Id = id;
            Name = name;
            ExtraTime = extraTime;
            LootPercent = lootPercent;
            UsedInEvents = usedInEvents;
        }
    }
}
