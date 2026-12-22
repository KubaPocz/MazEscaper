using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły kości (prototyp 2.0, Etap 2).
    /// - wartość kości na celu: wyrzucone oczka minus kary (Choroba, stres) plus premie stanowiska (cecha, Wprawa),
    ///   w granicach 1..DieFaces;
    /// - próg oczek (niski, średni, wysoki) i procent plonu z progu;
    /// - wymaganie celu (Opieka 4+) i wybór kości do celu (wysoka do produkcji, najniższa wystarczająca do reszty).
    /// Zmienia: nic. Używane przez: AssignmentRules, ProductionRules, DiceSystem, widoki, boty.
    /// </summary>
    public static class DiceRules
    {
        public static int RawValue(GameState state, int residentId, int dieIndex)
        {
            return state.Dice.Value(residentId, dieIndex);
        }

        // Kości mieszkańca dziś: na wyprawie 0 (nie rzucał).
        public static int Count(GameState state, int residentId)
        {
            return ExpeditionRules.IsAwayToday(state, residentId) ? 0 : state.Dice.Count(residentId);
        }

        public static List<int> FreeDice(GameState state, int residentId)
        {
            var free = new List<int>();
            int count = Count(state, residentId);
            for (int i = 0; i < count; i++)
            {
                if (!state.Assignments.IsAssigned(residentId, i))
                    free.Add(i);
            }
            return free;
        }

        // Zmiana oczek na tym celu: premie stanowiska (cecha, status przypisany do stanowiska) minus kary statusów.
        public static int PipModifier(GameState state, Resident resident, string targetId)
        {
            return PipBonus(state, resident, targetId) - PipPenalty(state.Config, resident);
        }

        // Kara oczek na każdej kości: statusy (Choroba) i stres.
        public static int PipPenalty(GameConfig config, Resident resident)
        {
            return StatusRules.PipPenalty(resident) + StressRules.PipPenalty(config, resident);
        }

        // Premia oczek na celu: cecha (Rolnik, Wodonosz, Majsterkowicz w warsztacie) i status na tym stanowisku (Wprawa).
        public static int PipBonus(GameState state, Resident resident, string targetId)
        {
            return TraitPipBonus(state, resident, targetId) + StatusRules.PipBonus(resident, targetId);
        }

        public static int TraitPipBonus(GameState state, Resident resident, string targetId)
        {
            if (resident.Trait == null)
                return 0;
            ActionDefinition action = state.Content.FindAction(targetId);
            if (action != null)
                return action.Kind == ActionKind.Workshop ? resident.Trait.WorkshopPipBonus : 0;
            PositionDefinition position = state.Content.FindPosition(targetId);
            if (position == null)
                return 0;
            switch (position.Resource)
            {
                case ResourceType.Food: return resident.Trait.FoodPipBonus;
                case ResourceType.Water: return resident.Trait.WaterPipBonus;
                default: return 0;
            }
        }

        public static int Clamp(GameConfig config, int value)
        {
            return Math.Max(1, Math.Min(config.DieFaces, value));
        }

        // Wartość kości liczona na tym celu (wymaganie, próg plonu).
        public static int EffectiveValue(GameState state, Resident resident, int dieIndex, string targetId)
        {
            return Clamp(state.Config, RawValue(state, resident.Id, dieIndex) + PipModifier(state, resident, targetId));
        }

        public static DieTier Tier(GameConfig config, int value)
        {
            if (value >= config.DieTierHighMin)
                return DieTier.High;
            return value >= config.DieTierMidMin ? DieTier.Mid : DieTier.Low;
        }

        public static int YieldPercent(GameConfig config, DieTier tier)
        {
            switch (tier)
            {
                case DieTier.Low: return config.DieYieldLowPercent;
                case DieTier.High: return config.DieYieldHighPercent;
                default: return 100;
            }
        }

        // Najmniejsza wartość kości dla celu: wymaganie czynności, inaczej dowolna kość.
        public static int MinValue(GameState state, string targetId)
        {
            ActionDefinition action = state.Content.FindAction(targetId);
            return action == null ? 1 : action.MinDieValue;
        }

        public static bool MeetsRequirement(GameState state, Resident resident, int dieIndex, string targetId)
        {
            return EffectiveValue(state, resident, dieIndex, targetId) >= MinValue(state, targetId);
        }

        // Kość, którą najlepiej położyć na cel (-1, gdy żadna wolna kość nie spełnia wymagania):
        // na stanowisko najwyższa (więcej plonu), na czynność i odpoczynek najniższa wystarczająca (wysokie zostają).
        public static int SuggestedDie(GameState state, Resident resident, string targetId)
        {
            bool production = state.Content.FindPosition(targetId) != null;
            int best = -1;
            int bestValue = 0;
            foreach (int index in FreeDice(state, resident.Id))
            {
                if (!MeetsRequirement(state, resident, index, targetId))
                    continue;
                int value = EffectiveValue(state, resident, index, targetId);
                if (best < 0 || (production ? value > bestValue : value < bestValue))
                {
                    best = index;
                    bestValue = value;
                }
            }
            return best;
        }

        // Przerzut: w dzień, kość wolna i zostały przerzuty.
        public static bool CanReroll(GameState state, int residentId, int dieIndex)
        {
            ResidentDice dice = state.Dice.Of(residentId);
            return state.Phase == Phase.Day && dice != null && state.Dice.Has(residentId, dieIndex)
                && dice.RerollsLeft > 0 && !state.Assignments.IsAssigned(residentId, dieIndex)
                && !ExpeditionRules.IsAwayToday(state, residentId);
        }
    }
}
