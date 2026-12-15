namespace Core
{
    /// <summary>
    /// Rola: produkcja jednej osoby na jednym stanowisku, rozbita na składniki (do wyświetlenia i do sumy).
    /// Base: punkty x jednostki za punkt. TraitBonus i StatusBonus: dodatkowe jednostki z premii procentowych
    /// (liczone od bazy, łącznie zaokrąglone w dół, więc Total = Base + TraitBonus + StatusBonus).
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
