namespace Core
{
    /// <summary>
    /// Rola: produkcja jednej osoby na jednym stanowisku, rozbita na składniki (do wyświetlenia i do sumy).
    /// Base: plon kości z oczek po karach. TraitBonus i StatusBonus: o ile więcej dają oczka z cechy i ze statusu.
    /// EventBonus: wydarzenia w osadzie. Total = Base + TraitBonus + StatusBonus + EventBonus.
    /// Tylko dane. Tworzy: ProductionRules.Breakdown.
    /// </summary>
    public readonly struct ProductionBreakdown
    {
        public ResourceType Resource { get; }
        public int Base { get; }
        public int TraitBonus { get; }
        public int StatusBonus { get; }
        // Premia (albo kara, np. Susza) z wydarzeń w osadzie.
        public int EventBonus { get; }

        public int Bonus => TraitBonus + StatusBonus + EventBonus;
        public int Total => Base + Bonus;

        public ProductionBreakdown(ResourceType resource, int baseUnits, int traitBonus, int statusBonus, int eventBonus = 0)
        {
            EventBonus = eventBonus;
            Resource = resource;
            Base = baseUnits;
            TraitBonus = traitBonus;
            StatusBonus = statusBonus;
        }
    }
}
