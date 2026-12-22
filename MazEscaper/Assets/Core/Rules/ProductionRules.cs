using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: produkcja z planu dnia (prototyp 2.0, Etap 2). Każda kość na stanowisku liczy się osobno:
    /// podstawa zasobu (FoodWaterPerDie, WoodStonePerDie) x procent progu oczek (1-2: 50%, 3-4: 100%, 5-6: 150%).
    /// Oczka kości: wyrzucone minus kary (Choroba), plus cecha (Rolnik, Wodonosz), plus status stanowiska (Wprawa).
    /// Wydarzenia w osadzie (Susza) zmieniają wynik procentowo.
    /// Breakdown to jedno źródło liczb: suma dla wieczoru i prognozy, rozbicie dla ekranu przydziału.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, prognoza, widoki, boty.
    /// </summary>
    public static class ProductionRules
    {
        // Podstawa plonu jednej kości ze średniego progu. Zasoby bez produkcji dają 0.
        public static int UnitsPerDie(GameConfig config, ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food:
                case ResourceType.Water:
                    return config.FoodWaterPerDie;
                case ResourceType.Wood:
                case ResourceType.Stone:
                    return config.WoodStonePerDie;
                default:
                    return 0;
            }
        }

        // Plon kości o tej wartości (już po premiach i karach).
        public static int UnitsForValue(GameConfig config, ResourceType type, int value)
        {
            return UnitsPerDie(config, type) * DiceRules.YieldPercent(config, DiceRules.Tier(config, value)) / 100;
        }

        // Ile da ta kość na tym stanowisku (także zanim zostanie położona: podgląd dla widoku i bota), bez wydarzeń.
        public static int DieUnits(GameState state, Resident resident, int dieIndex, string positionId)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            if (position == null)
                return 0;
            return UnitsForValue(state.Config, position.Resource, DiceRules.EffectiveValue(state, resident, dieIndex, positionId));
        }

        // Produkcja osoby na stanowisku z kości położonych dziś. Nieznane stanowisko albo osoba: zero.
        // Rozbicie: Base z oczek po karach, TraitBonus i StatusBonus: o ile więcej dają oczka z cechy i ze statusu
        // (liczone kolejno, więc suma części zawsze równa się całości), EventBonus: wydarzenia od plonu z kości.
        // dayOffset: dzień, dla którego liczymy wydarzenia (0 = dziś; prognoza pyta o kolejne dni tym samym planem).
        public static ProductionBreakdown Breakdown(GameState state, int residentId, string positionId, int dayOffset = 0)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (position == null || resident == null)
                return new ProductionBreakdown(position != null ? position.Resource : default, 0, 0, 0);

            GameConfig config = state.Config;
            int penalty = DiceRules.PipPenalty(config, resident);
            int traitPips = DiceRules.TraitPipBonus(state, resident, positionId);
            int statusPips = StatusRules.PipBonus(resident, positionId);
            int baseUnits = 0;
            int traitBonus = 0;
            int statusBonus = 0;
            foreach (int index in state.Assignments.DiceIndexes(residentId, positionId))
            {
                int raw = state.Dice.Value(residentId, index);
                int plain = UnitsForValue(config, position.Resource, DiceRules.Clamp(config, raw - penalty));
                int withTrait = UnitsForValue(config, position.Resource, DiceRules.Clamp(config, raw - penalty + traitPips));
                int full = UnitsForValue(config, position.Resource, DiceRules.Clamp(config, raw - penalty + traitPips + statusPips));
                baseUnits += plain;
                traitBonus += withTrait - plain;
                statusBonus += full - withTrait;
            }
            int eventPercent = SettlementEventRules.ProductionPercent(state, position.Resource, dayOffset);
            int eventBonus = (baseUnits + traitBonus + statusBonus) * eventPercent / 100;
            return new ProductionBreakdown(position.Resource, baseUnits, traitBonus, statusBonus, eventBonus);
        }

        public static int Produced(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (position.Resource != resource)
                    continue;
                foreach (Resident resident in state.Residents)
                {
                    // Prognoza powtarza dzisiejszy plan; kto w tym dniu będzie na wyprawie, nie pracuje.
                    if (ExpeditionRules.IsAway(state, resident.Id, state.CurrentDay + dayOffset))
                        continue;
                    total += Breakdown(state, resident.Id, position.Id, dayOffset).Total;
                }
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
    }
}
