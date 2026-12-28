using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: ulepszenie osady (GDD 4.2): budowane raz i na stałe za surowce oraz kości pracy (GameConfig.ConstructionDice).
    /// PositionId i ThresholdBonus: o tyle więcej daje każdy próg sumy oczek na tym stanowisku.
    /// RestStressRelief: o tyle procent więcej stresu zdejmuje dzień wolny. RestedExtraDays: o tyle dni dłużej trwa Wypoczęty.
    /// RestDaysReduction: o tyle mniej dni wolnych trzeba, żeby zdjąć status (nie mniej niż 1).
    /// StorageResource, StorageBonus: o tyle więcej tego surowca mieści magazyn. SpoilagePercent: jaka część żywności psuje się w porównaniu ze zwykłym magazynem (100 = bez zmian).
    /// ImmuneEventIds: wydarzenia, które nie robią już osadzie nic złego. SoftenedEventId, SoftenPercent: o tyle procent słabsza kara do produkcji z tego wydarzenia.
    /// UpkeepPositionId, UpkeepReduction: to stanowisko zużywa dziennie o tyle mniej materiału.
    /// Tylko dane. Tworzy: GameContent. Używają: SettlementUpgradeRules, ConstructionSystem, widoki.
    /// </summary>
    public class SettlementUpgradeDefinition
    {
        public string Id { get; }
        public string Name { get; }
        // Krótko, co powstaje; dokładne działanie opisuje UI z pól poniżej.
        public string Description { get; }
        public int WoodCost { get; }
        public int StoneCost { get; }
        public string PositionId { get; }
        public int ThresholdBonus { get; }
        public int RestStressRelief { get; }
        public int RestedExtraDays { get; }
        public int RestDaysReduction { get; }
        public ResourceType StorageResource { get; }
        public int StorageBonus { get; }
        public int SpoilagePercent { get; }
        public IReadOnlyList<string> ImmuneEventIds { get; }
        public string SoftenedEventId { get; }
        public int SoftenPercent { get; }
        public string UpkeepPositionId { get; }
        public int UpkeepReduction { get; }

        public SettlementUpgradeDefinition(string id, string name, string description, int woodCost, int stoneCost,
            string positionId = null, int thresholdBonus = 0, int restStressRelief = 0, int restedExtraDays = 0,
            ResourceType storageResource = ResourceType.Food, int storageBonus = 0, int spoilagePercent = 100,
            IReadOnlyList<string> immuneEventIds = null, string softenedEventId = null, int softenPercent = 0,
            string upkeepPositionId = null, int upkeepReduction = 0, int restDaysReduction = 0)
        {
            if (woodCost < 0 || stoneCost < 0)
                throw new ArgumentException($"Ulepszenie osady '{id}': koszt nie moze byc ujemny.");
            if (thresholdBonus < 0 || restStressRelief < 0 || restedExtraDays < 0 || restDaysReduction < 0 || storageBonus < 0 || upkeepReduction < 0)
                throw new ArgumentException($"Ulepszenie osady '{id}': premia nie moze byc ujemna.");
            if ((positionId != null) != (thresholdBonus > 0))
                throw new ArgumentException($"Ulepszenie osady '{id}': premia progu wymaga stanowiska, a stanowisko premii.");
            if (spoilagePercent < 0 || spoilagePercent > 100 || softenPercent < 0 || softenPercent > 100)
                throw new ArgumentException($"Ulepszenie osady '{id}': procent musi byc w zakresie 0-100.");
            if ((softenedEventId != null) != (softenPercent > 0) || (upkeepPositionId != null) != (upkeepReduction > 0))
                throw new ArgumentException($"Ulepszenie osady '{id}': oslabienie wymaga wydarzenia, a mniejsze zuzycie stanowiska.");
            ImmuneEventIds = immuneEventIds ?? new string[0];
            if (thresholdBonus == 0 && restStressRelief == 0 && restedExtraDays == 0 && restDaysReduction == 0 && storageBonus == 0 && spoilagePercent == 100
                && ImmuneEventIds.Count == 0 && softenPercent == 0 && upkeepReduction == 0)
                throw new ArgumentException($"Ulepszenie osady '{id}' nic nie daje.");
            Id = id;
            Name = name;
            Description = description;
            WoodCost = woodCost;
            StoneCost = stoneCost;
            PositionId = positionId;
            ThresholdBonus = thresholdBonus;
            RestStressRelief = restStressRelief;
            RestedExtraDays = restedExtraDays;
            RestDaysReduction = restDaysReduction;
            StorageResource = storageResource;
            StorageBonus = storageBonus;
            SpoilagePercent = spoilagePercent;
            SoftenedEventId = softenedEventId;
            SoftenPercent = softenPercent;
            UpkeepPositionId = upkeepPositionId;
            UpkeepReduction = upkeepReduction;
        }

        public int Cost(ResourceType resource)
        {
            return resource == ResourceType.Wood ? WoodCost : resource == ResourceType.Stone ? StoneCost : 0;
        }
    }
}
