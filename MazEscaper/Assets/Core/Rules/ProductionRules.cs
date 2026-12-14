namespace Core
{
    /// <summary>
    /// Rola: produkcja z planu dnia (GDD 4.6): punkty x jednostki za punkt, plus premie procentowe
    /// z cechy (Rolnik, Wodonosz) i ze statusów na tym stanowisku (Wprawa). Wynik w dół.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, prognoza.
    /// </summary>
    public static class ProductionRules
    {
        // Ile jednostek daje 1 punkt akcji (GDD 4.6). Zasoby bez produkcji dają 0.
        public static int UnitsPerPoint(GameConfig config, ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food:
                case ResourceType.Water:
                    return config.FoodWaterPerActionPoint;
                case ResourceType.Wood:
                case ResourceType.Stone:
                    return config.WoodStonePerActionPoint;
                default:
                    return 0;
            }
        }

        public static int Produced(GameState state, ResourceType resource)
        {
            int total = 0;
            foreach (Assignment entry in state.Assignments.Entries)
            {
                PositionDefinition position = state.Content.FindPosition(entry.TargetId);
                if (position == null || position.Resource != resource)
                    continue;

                Resident resident = AssignmentRules.FindResident(state, entry.ResidentId);
                int baseUnits = entry.Points * UnitsPerPoint(state.Config, resource);
                int bonus = BonusPercent(resident, resource)
                    + (resident != null ? StatusRules.ProductionBonusPercent(resident, position.Id) : 0);
                total += baseUnits * (100 + bonus) / 100;
            }
            return total;
        }

        private static int BonusPercent(Resident resident, ResourceType resource)
        {
            if (resident == null || resident.Trait == null)
                return 0;

            switch (resource)
            {
                case ResourceType.Food: return resident.Trait.FoodProductionPercent;
                case ResourceType.Water: return resident.Trait.WaterProductionPercent;
                default: return 0;
            }
        }
    }
}