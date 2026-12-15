namespace Core
{
    /// <summary>
    /// Rola: produkcja z planu dnia (GDD 4.6): punkty x jednostki za punkt, plus premie procentowe
    /// z cechy (Rolnik, Wodonosz) i ze statusów na tym stanowisku (Wprawa).
    /// Breakdown to jedno źródło liczb: suma dla wieczoru i prognozy, rozbicie dla ekranu przydziału.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, prognoza, widoki.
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

        // Produkcja osoby na stanowisku przy dzisiejszych punktach. Nieznane stanowisko albo osoba: zero.
        // Premie liczone razem: bonus = baza * (cecha% + status% + wydarzenie%) / 100 (obcięte do całości),
        // dzielony na części, z resztą przy cesze (żeby suma części zawsze równała się całości).
        // dayOffset: dzień, dla którego liczymy wydarzenia (0 = dziś; prognoza pyta o kolejne dni tym samym planem).
        public static ProductionBreakdown Breakdown(GameState state, int residentId, string positionId, int dayOffset = 0)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (position == null || resident == null)
                return new ProductionBreakdown(position != null ? position.Resource : default, 0, 0, 0);

            int points = state.Assignments.GetPoints(residentId, positionId);
            int baseUnits = points * UnitsPerPoint(state.Config, position.Resource);
            int traitPercent = TraitBonusPercent(resident, position.Resource);
            int statusPercent = StatusRules.ProductionBonusPercent(resident, positionId);
            int eventPercent = SettlementEventRules.ProductionPercent(state, position.Resource, dayOffset);

            int bonus = baseUnits * (traitPercent + statusPercent + eventPercent) / 100;
            int statusBonus = baseUnits * statusPercent / 100;
            int eventBonus = baseUnits * eventPercent / 100;
            return new ProductionBreakdown(position.Resource, baseUnits, bonus - statusBonus - eventBonus, statusBonus, eventBonus);
        }

        public static int Produced(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (Assignment entry in state.Assignments.Entries)
            {
                PositionDefinition position = state.Content.FindPosition(entry.TargetId);
                if (position == null || position.Resource != resource)
                    continue;
                // Prognoza powtarza dzisiejszy plan; kto w tym dniu będzie na wyprawie, nie pracuje.
                if (ExpeditionRules.IsAway(state, entry.ResidentId, state.CurrentDay + dayOffset))
                    continue;
                total += Breakdown(state, entry.ResidentId, entry.TargetId, dayOffset).Total;
            }
            return total;
        }

        // Ile da stanowisko łącznie (nagłówek kolumny).
        public static int ProducedOn(GameState state, string positionId)
        {
            int total = 0;
            foreach (Resident resident in state.Residents)
                total += Breakdown(state, resident.Id, positionId).Total;
            return total;
        }

        private static int TraitBonusPercent(Resident resident, ResourceType resource)
        {
            if (resident.Trait == null)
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
