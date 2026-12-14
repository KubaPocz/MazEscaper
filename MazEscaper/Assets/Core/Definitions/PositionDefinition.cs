namespace Core
{
    /// <summary>
    /// Rola: szablon stanowiska produkcyjnego (GDD 4.6): co produkuje i ile punktów dziennie przyjmuje.
    /// RiskStatusId: status, który może dostać pracujący tu mieszkaniec (GDD 5.6, np. Oparzenie na uprawie);
    /// szansa za punkt jest w GameConfig.RiskChancePerPoint. null = stanowisko bez ryzyka.
    /// Używane przez: GameContent, AssignmentRules, ProductionRules, ActivityRules.
    /// </summary>
    public class PositionDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public ResourceType Resource { get; }
        public int PointLimitPerDay { get; }
        public string RiskStatusId { get; }

        public PositionDefinition(string id, string name, ResourceType resource, int pointLimitPerDay, string riskStatusId = null)
        {
            Id = id;
            Name = name;
            Resource = resource;
            PointLimitPerDay = pointLimitPerDay;
            RiskStatusId = string.IsNullOrEmpty(riskStatusId) ? null : riskStatusId;
        }
    }
}
