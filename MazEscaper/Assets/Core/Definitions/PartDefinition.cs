using System;

namespace Core
{
    /// <summary>
    /// Rola: rodzaj części z labiryntu (GDD 4.10): składnik przepisu, a dołożona przy wytwarzaniu ulepszenie przedmiotu.
    /// Ulepszenie działa w każdym przedmiocie tak samo, zgodnie z tym, czym jest część:
    /// ExtraUses: więcej użyć (Blacha). ReturnsRecipePart: po ostatnim użyciu wraca część z przepisu (Drut).
    /// FreesCrewSlot: przedmiot nie zajmuje miejsca w ekipie (Pasek). StressReliefPerDay: mniej stresu za dzień w labiryncie
    /// dla każdego (Płótno). ExtraTime: czas misji (Sprężyna). RevealsSurprises: niespodzianki widać od startu (Szkło).
    /// Żarówka i Hak rozwiązują zdarzenia: mówi o tym opcja zdarzenia (ExpeditionOptionDefinition.UpgradePartId).
    /// Tylko dane. Używają: EquipmentItem, WorkshopRules, PartSystem, widoki.
    /// </summary>
    public class PartDefinition
    {
        public string Id { get; }
        public string Name { get; }
        // Krotko, czym jest i co daje; dokladne dzialanie opisuje UI z pol ponizej.
        public string Description { get; }
        public int ExtraUses { get; }
        public bool ReturnsRecipePart { get; }
        public bool FreesCrewSlot { get; }
        public int StressReliefPerDay { get; }
        public int ExtraTime { get; }
        public bool RevealsSurprises { get; }

        public PartDefinition(string id, string name, string description, int extraUses = 0, bool returnsRecipePart = false, bool freesCrewSlot = false,
            int stressReliefPerDay = 0, int extraTime = 0, bool revealsSurprises = false)
        {
            if (extraUses < 0 || stressReliefPerDay < 0 || extraTime < 0)
                throw new ArgumentException($"Część '{id}': premia nie może być ujemna.");
            Id = id;
            Name = name;
            Description = description;
            ExtraUses = extraUses;
            ReturnsRecipePart = returnsRecipePart;
            FreesCrewSlot = freesCrewSlot;
            StressReliefPerDay = stressReliefPerDay;
            ExtraTime = extraTime;
            RevealsSurprises = revealsSurprises;
        }
    }
}
