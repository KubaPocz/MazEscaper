using System;

namespace Core
{
    /// <summary>
    /// Rola: szablon stanowiska produkcyjnego (GDD 4.6): co produkuje i ile kości dziennie przyjmuje.
    /// UnitsPerPip: tyle surowca daje jedno oczko (żywność i woda 2, drewno i kamień 1).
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

        public PositionDefinition(string id, string name, ResourceType resource, int diceLimitPerDay, string riskStatusId = null,
            int unitsPerPip = 1)
        {
            if (unitsPerPip < 1)
                throw new ArgumentException($"Stanowisko '{id}': oczko musi dawac co najmniej 1 surowca.");
            Id = id;
            Name = name;
            Resource = resource;
            DiceLimitPerDay = diceLimitPerDay;
            RiskStatusId = string.IsNullOrEmpty(riskStatusId) ? null : riskStatusId;
            UnitsPerPip = unitsPerPip;
        }
    }
}
