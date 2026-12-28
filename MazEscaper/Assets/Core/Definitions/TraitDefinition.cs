namespace Core
{
    /// <summary>
    /// Rola: szablon cechy pasywnej (GDD 5.7). Nie zmienia się w grze.
    /// ConsumptionReduction: o tyle jednostek żywności i wody mniej zjada i wypija ta osoba, niezależnie od porcji (Skromny).
    /// FoodPipBonus, WaterPipBonus: dodatkowe oczka na każdej kości na stanowisku z tym zasobem (Rolnik, Wodonosz).
    /// WorkshopUpgradeSlots: dodatkowe miejsca na ulepszenia w robionym przedmiocie (Majsterkowicz). CarePipBonus: w Opiece i Rozmowie (Opiekun).
    /// Kind: osadowa albo labiryntowa. Co daje cecha labiryntowa, mówią opcje zdarzeń (ExpeditionOptionDefinition.TraitId).
    /// Używane przez: Resident, ProductionRules, ConsumptionRules, ResidentGenerator.
    /// </summary>
    public class TraitDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public TraitKind Kind { get; }
        public int FoodPipBonus { get; }
        public int WaterPipBonus { get; }
        public int ConsumptionReduction { get; }
        public int WorkshopUpgradeSlots { get; }
        public int CarePipBonus { get; }

        public TraitDefinition(string id, string name, TraitKind kind, int foodPipBonus = 0, int waterPipBonus = 0,
            int consumptionReduction = 0, int workshopUpgradeSlots = 0, int carePipBonus = 0)
        {
            Id = id;
            Name = name;
            Kind = kind;
            FoodPipBonus = foodPipBonus;
            WaterPipBonus = waterPipBonus;
            ConsumptionReduction = consumptionReduction;
            WorkshopUpgradeSlots = workshopUpgradeSlots;
            CarePipBonus = carePipBonus;
        }
    }
}