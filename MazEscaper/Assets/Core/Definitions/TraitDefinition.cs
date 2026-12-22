namespace Core
{
    /// <summary>
    /// Rola: szablon cechy pasywnej (GDD 5.7). Nie zmienia się w grze.
    /// Procenty: 25 = +25%, -25 = -25%. Efekty, których jeszcze nie ma w grze, zostają zerem.
    /// FoodPipBonus, WaterPipBonus: dodatkowe oczka na każdej kości na stanowisku z tym zasobem (Rolnik, Wodonosz).
    /// WorkshopPipBonus: dodatkowe oczka na kości w warsztacie (Majsterkowicz).
    /// Ulgi w zdarzeniach labiryntu (Tropiciel, Twardziel) są w opcjach zdarzeń (ExpeditionOptionDefinition.TraitId).
    /// Używane przez: Resident, ProductionRules, ConsumptionRules, ResidentGenerator.
    /// </summary>
    public class TraitDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public TraitDomain Domain { get; }
        public int FoodPipBonus { get; }
        public int WaterPipBonus { get; }
        public int ConsumptionPercent { get; }
        public int WorkshopPipBonus { get; }

        public TraitDefinition(string id, string name, TraitDomain domain, int foodPipBonus = 0, int waterPipBonus = 0,
            int consumptionPercent = 0, int workshopPipBonus = 0)
        {
            Id = id;
            Name = name;
            Domain = domain;
            FoodPipBonus = foodPipBonus;
            WaterPipBonus = waterPipBonus;
            ConsumptionPercent = consumptionPercent;
            WorkshopPipBonus = workshopPipBonus;
        }
        
    }
}