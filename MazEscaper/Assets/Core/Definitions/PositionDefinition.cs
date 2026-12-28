using System;

namespace Core
{
    /// <summary>
    /// Rola: szablon stanowiska produkcyjnego (GDD 4.6): co produkuje i ile kości dziennie przyjmuje.
    /// UnitsPerPip: tyle surowca daje jedno oczko (żywność i woda 2, drewno i kamień 1).
    /// UpkeepResource, UpkeepAmount: materiał zużywany w każdym dniu pracy, niezależnie od liczby kości; bez niego oczko daje UnitsWithoutUpkeep.
    /// PairBonus: premia za każdą parę kości z tym samym wyrzuconym wynikiem. HighDieBonus: za każdą kość z wyrzuconym co najmniej HighDieMin.
    /// HasDeposit: stanowisko wydobywa ze złoża, które się kończy (DepositStore).
    /// RiskStatusId: status, który może dostać pracujący tu mieszkaniec (GDD 5.6, np. Oparzenie na uprawie);
    /// szansa za punkt jest w GameConfig.RiskChancePerDie. null = stanowisko bez ryzyka.
    /// Używane przez: GameContent, AssignmentRules, ProductionRules, ActivityRules.
    /// </summary>
    public class PositionDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public ResourceType Resource { get; }
        public int DiceLimitPerDay { get; }
        public string RiskStatusId { get; }
        public int UnitsPerPip { get; }
        public ResourceType UpkeepResource { get; }
        public int UpkeepAmount { get; }
        public int UnitsWithoutUpkeep { get; }
        public int PairBonus { get; }
        public int HighDieMin { get; }
        public int HighDieBonus { get; }
        public bool HasDeposit { get; }

        public PositionDefinition(string id, string name, ResourceType resource, int diceLimitPerDay, string riskStatusId = null,
            int unitsPerPip = 1, ResourceType upkeepResource = ResourceType.Wood, int upkeepAmount = 0, int unitsWithoutUpkeep = 0,
            int pairBonus = 0, int highDieMin = 0, int highDieBonus = 0, bool hasDeposit = false)
        {
            if (upkeepAmount < 0 || pairBonus < 0 || highDieBonus < 0)
                throw new ArgumentException($"Stanowisko '{id}': oplata i premie nie moga byc ujemne.");
            if (upkeepAmount > 0 && (unitsWithoutUpkeep < 0 || unitsWithoutUpkeep >= unitsPerPip))
                throw new ArgumentException($"Stanowisko '{id}': bez materialu oczko musi dawac mniej niz z nim.");
            if (highDieBonus > 0 && highDieMin < 1)
                throw new ArgumentException($"Stanowisko '{id}': premia za mocna kosc wymaga jej wartosci.");
            if (unitsPerPip < 1)
                throw new ArgumentException($"Stanowisko '{id}': oczko musi dawac co najmniej 1 surowca.");
            Id = id;
            Name = name;
            Resource = resource;
            DiceLimitPerDay = diceLimitPerDay;
            RiskStatusId = string.IsNullOrEmpty(riskStatusId) ? null : riskStatusId;
            UnitsPerPip = unitsPerPip;
            UpkeepResource = upkeepResource;
            UpkeepAmount = upkeepAmount;
            UnitsWithoutUpkeep = upkeepAmount > 0 ? unitsWithoutUpkeep : unitsPerPip;
            PairBonus = pairBonus;
            HighDieMin = highDieMin;
            HighDieBonus = highDieBonus;
            HasDeposit = hasDeposit;
        }
    }
}
