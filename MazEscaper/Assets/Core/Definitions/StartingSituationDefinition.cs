using System;

namespace Core
{
    /// <summary>
    /// Rola: sytuacja startowa (GDD 4.11): losowana na początku gry, z jednym plusem i jednym minusem.
    /// PositionId, ThresholdBonusPercent: jaka część premii z progów zostaje na tym stanowisku (100 = cała).
    /// ExtraPartsPerSector: o tyle więcej części w każdym sektorze z częściami. FrequentEventId, EventWeightPercent: szansa tego wydarzenia.
    /// CheaperUpgradeId, UpgradeCostPercent: cena tego ulepszenia osady. KnownItemSchematics: ile schematów przedmiotów osada zna od początku.
    /// FoodWaterCapacity, StartingSupplies: pojemność i zapas żywności i wody (0 = jak w configu). ClosingDaysChange: o tyle dni dłuższy licznik.
    /// Tylko dane. Tworzy: GameContent. Używają: SituationRules, SituationSystem, widoki.
    /// </summary>
    public class StartingSituationDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        // Minus i plus jednym zdaniem, tak jak widzi je gracz.
        public string HarderText { get; }
        public string EasierText { get; }
        public string PositionId { get; }
        public int ThresholdBonusPercent { get; }
        public int ExtraPartsPerSector { get; }
        public string FrequentEventId { get; }
        public int EventWeightPercent { get; }
        public string CheaperUpgradeId { get; }
        public int UpgradeCostPercent { get; }
        public int KnownItemSchematics { get; }
        public int FoodWaterCapacity { get; }
        public int StartingSupplies { get; }
        public int ClosingDaysChange { get; }

        public StartingSituationDefinition(string id, string name, string description, string harderText, string easierText,
            string positionId = null, int thresholdBonusPercent = 100, int extraPartsPerSector = 0,
            string frequentEventId = null, int eventWeightPercent = 100, string cheaperUpgradeId = null, int upgradeCostPercent = 100,
            int knownItemSchematics = 0, int foodWaterCapacity = 0, int startingSupplies = 0, int closingDaysChange = 0)
        {
            if (string.IsNullOrEmpty(harderText) || string.IsNullOrEmpty(easierText))
                throw new ArgumentException($"Sytuacja '{id}': gracz musi znac plus i minus.");
            if (thresholdBonusPercent < 0 || eventWeightPercent < 0 || upgradeCostPercent < 0 || extraPartsPerSector < 0
                || knownItemSchematics < 0 || foodWaterCapacity < 0 || startingSupplies < 0)
                throw new ArgumentException($"Sytuacja '{id}': wartosc nie moze byc ujemna.");
            if ((positionId != null) != (thresholdBonusPercent != 100) || (frequentEventId != null) != (eventWeightPercent != 100)
                || (cheaperUpgradeId != null) != (upgradeCostPercent != 100))
                throw new ArgumentException($"Sytuacja '{id}': procent wymaga stanowiska, wydarzenia albo ulepszenia, i odwrotnie.");
            Id = id;
            Name = name;
            Description = description;
            HarderText = harderText;
            EasierText = easierText;
            PositionId = positionId;
            ThresholdBonusPercent = thresholdBonusPercent;
            ExtraPartsPerSector = extraPartsPerSector;
            FrequentEventId = frequentEventId;
            EventWeightPercent = eventWeightPercent;
            CheaperUpgradeId = cheaperUpgradeId;
            UpgradeCostPercent = upgradeCostPercent;
            KnownItemSchematics = knownItemSchematics;
            FoodWaterCapacity = foodWaterCapacity;
            StartingSupplies = startingSupplies;
            ClosingDaysChange = closingDaysChange;
        }
    }
}
