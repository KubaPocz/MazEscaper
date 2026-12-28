namespace Core
{
    /// <summary>
    /// Rola: produkcja z planu dnia. Stanowisko sumuje oczka wszystkich leżących na nim kości; oczko daje PositionDefinition.UnitsPerPip surowca,
    /// a suma od progów YieldThresholds daje premię (tylko najwyższy osiągnięty próg), większą po ulepszeniu stanowiska.
    /// Oczka kości: wyrzucone minus kary (Choroba, stres), plus cecha (Rolnik, Wodonosz), plus status stanowiska (Wprawa).
    /// Wydarzenia w osadzie (Susza) zmieniają procentowo plon całego stanowiska.
    /// Station to jedno źródło liczb dla wieczoru, prognozy i ekranu; Breakdown mówi, ile dokłada jedna osoba.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, prognoza, widoki, boty.
    /// </summary>
    public static class ProductionRules
    {
        // Premia za sumę oczek; poniżej pierwszego progu 0. Kolejność progów w configu nie ma znaczenia.
        public static int BonusFor(GameConfig config, int pips)
        {
            YieldThreshold? reached = null;
            foreach (YieldThreshold threshold in config.YieldThresholds)
            {
                if (threshold.Pips <= pips && (!reached.HasValue || threshold.Pips > reached.Value.Pips))
                    reached = threshold;
            }
            return reached?.Bonus ?? 0;
        }

        // Premia na tym stanowisku: ulepszenie osady podnosi każdy osiągnięty próg.
        public static int BonusFor(GameState state, string positionId, int pips)
        {
            int bonus = BonusFor(state.Config, pips);
            return bonus == 0 ? 0 : bonus + SettlementUpgradeRules.ThresholdBonus(state, positionId);
        }

        // Najbliższy próg powyżej tej sumy albo null, gdy najwyższy jest osiągnięty.
        public static YieldThreshold? NextThreshold(GameConfig config, int pips)
        {
            YieldThreshold? next = null;
            foreach (YieldThreshold threshold in config.YieldThresholds)
            {
                if (threshold.Pips > pips && (!next.HasValue || threshold.Pips < next.Value.Pips))
                    next = threshold;
            }
            return next;
        }

        // Oczka osoby na stanowisku z kości położonych dziś. Nieznane stanowisko albo osoba: zero.
        // Części liczone kolejno (każda suma co najmniej 1), więc ich suma zawsze równa się całości.
        public static ProductionBreakdown Breakdown(GameState state, int residentId, string positionId)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (position == null || resident == null)
                return new ProductionBreakdown(position != null ? position.Resource : default, 0, 0, 0);

            GameConfig config = state.Config;
            int penalty = DiceRules.PipPenalty(config, resident);
            int traitPips = DiceRules.TraitPipBonus(state, resident, positionId);
            int statusPips = StatusRules.PipBonus(resident, positionId);
            int basePips = 0;
            int traitBonus = 0;
            int statusBonus = 0;
            foreach (int index in state.Assignments.DiceIndexes(residentId, positionId))
            {
                int raw = state.Dice.Value(residentId, index);
                int plain = DiceRules.Clamp(raw - penalty);
                int withTrait = DiceRules.Clamp(raw - penalty + traitPips);
                int full = DiceRules.Clamp(raw - penalty + traitPips + statusPips);
                basePips += plain;
                traitBonus += withTrait - plain;
                statusBonus += full - withTrait;
            }
            return new ProductionBreakdown(position.Resource, basePips, traitBonus, statusBonus);
        }

        // Plon stanowiska z dzisiejszego planu. dayOffset: dzień, dla którego liczymy wydarzenia i nieobecnych
        // (0 = dziś; prognoza powtarza dzisiejszy plan, ale kto będzie wtedy na wyprawie, nie pracuje).
        public static StationYield Station(GameState state, string positionId, int dayOffset = 0)
        {
            return YieldOf(state, positionId, PipsOn(state, positionId, dayOffset), dayOffset);
        }

        public static int Produced(GameState state, ResourceType resource, int dayOffset = 0)
        {
            int total = 0;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (position.Resource == resource)
                    total += Station(state, position.Id, dayOffset).Total;
            }
            return total;
        }

        // O ile wzrośnie plon stanowiska, gdy położy się na nim jeszcze tę wolną kość (z ewentualnym progiem).
        public static int DieGain(GameState state, Resident resident, int dieIndex, string positionId)
        {
            if (state.Content.FindPosition(positionId) == null)
                return 0;
            int pips = PipsOn(state, positionId, 0);
            int added = DiceRules.EffectiveValue(state, resident, dieIndex, positionId);
            return YieldOf(state, positionId, pips + added, 0).Total - YieldOf(state, positionId, pips, 0).Total;
        }

        private static int PipsOn(GameState state, string positionId, int dayOffset)
        {
            int pips = 0;
            foreach (Resident resident in state.Residents)
            {
                if (!ExpeditionRules.IsAway(state, resident.Id, state.CurrentDay + dayOffset))
                    pips += Breakdown(state, resident.Id, positionId).Total;
            }
            return pips;
        }

        private static StationYield YieldOf(GameState state, string positionId, int pips, int dayOffset)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            if (position == null)
                return default;
            int bonus = BonusFor(state, positionId, pips);
            int baseAmount = pips * position.UnitsPerPip;
            int eventBonus = (baseAmount + bonus) * SettlementEventRules.ProductionPercent(state, position.Resource, dayOffset) / 100;
            YieldThreshold? next = NextThreshold(state.Config, pips);
            int nextBonus = next.HasValue ? BonusFor(state, positionId, next.Value.Pips) : 0;
            return new StationYield(position.Resource, pips, baseAmount, bonus, eventBonus, next?.Pips ?? 0, nextBonus);
        }
    }
}
