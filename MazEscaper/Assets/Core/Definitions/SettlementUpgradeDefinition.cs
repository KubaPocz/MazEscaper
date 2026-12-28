using System;

namespace Core
{
    /// <summary>
    /// Rola: ulepszenie osady (GDD 4.2): budowane raz i na stałe za surowce oraz kości pracy (GameConfig.ConstructionDice).
    /// PositionId i ThresholdBonus: o tyle więcej daje każdy próg sumy oczek na tym stanowisku.
    /// RestStressRelief: o tyle procent więcej stresu zdejmuje dzień wolny.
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

        public SettlementUpgradeDefinition(string id, string name, string description, int woodCost, int stoneCost,
            string positionId = null, int thresholdBonus = 0, int restStressRelief = 0)
        {
            if (woodCost < 0 || stoneCost < 0)
                throw new ArgumentException($"Ulepszenie osady '{id}': koszt nie moze byc ujemny.");
            if (thresholdBonus < 0 || restStressRelief < 0)
                throw new ArgumentException($"Ulepszenie osady '{id}': premia nie moze byc ujemna.");
            if ((positionId != null) != (thresholdBonus > 0))
                throw new ArgumentException($"Ulepszenie osady '{id}': premia progu wymaga stanowiska, a stanowisko premii.");
            if (thresholdBonus == 0 && restStressRelief == 0)
                throw new ArgumentException($"Ulepszenie osady '{id}' nic nie daje.");
            Id = id;
            Name = name;
            Description = description;
            WoodCost = woodCost;
            StoneCost = stoneCost;
            PositionId = positionId;
            ThresholdBonus = thresholdBonus;
            RestStressRelief = restStressRelief;
        }

        public int Cost(ResourceType resource)
        {
            return resource == ResourceType.Wood ? WoodCost : resource == ResourceType.Stone ? StoneCost : 0;
        }
    }
}
