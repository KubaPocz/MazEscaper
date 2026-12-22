namespace Core
{
    /// <summary>
    /// Rola: ile oczek jedna osoba dokłada do stanowiska, rozbite na składniki.
    /// Base: oczka po karach. TraitBonus i StatusBonus: o ile więcej dają cecha i status (Wprawa).
    /// Premia progu i wydarzenia dotyczą całego stanowiska (StationYield).
    /// Tylko dane. Tworzy: ProductionRules.Breakdown.
    /// </summary>
    public readonly struct ProductionBreakdown
    {
        public ResourceType Resource { get; }
        public int Base { get; }
        public int TraitBonus { get; }
        public int StatusBonus { get; }

        public int Total => Base + TraitBonus + StatusBonus;

        public ProductionBreakdown(ResourceType resource, int basePips, int traitBonus, int statusBonus)
        {
            Resource = resource;
            Base = basePips;
            TraitBonus = traitBonus;
            StatusBonus = statusBonus;
        }
    }
}
