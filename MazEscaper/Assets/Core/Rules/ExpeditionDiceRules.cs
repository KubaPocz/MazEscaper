using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły puli kości ekipy (prototyp 2.0, Etap 4).
    /// - Requirement: wymaganie opcji po uldze za cechę w ekipie;
    /// - Suggest: najtańszy zestaw wolnych kości, który je spełnia;
    /// - CanReroll: przerzut kości z puli (przerzuty wnoszą Wypoczęci).
    /// Zmienia: nic. Używane przez: ExpeditionEventRules, ExpeditionDiceSystem, widok decyzji, boty.
    /// </summary>
    public static class ExpeditionDiceRules
    {
        // Ulga za cechę liczy się raz, gdy ktokolwiek w ekipie ją ma.
        public static DiceRequirement Requirement(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            return HasTraitRelief(state, expedition, option) ? option.Requirement.Lowered(option.TraitPips) : option.Requirement;
        }

        public static bool HasTraitRelief(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            return option.TraitId != null && option.TraitPips > 0 && ExpeditionEventRules.TeamHasTrait(state, expedition, option.TraitId);
        }

        // Wartości wskazanych kości albo null, gdy któraś jest wydana, nie istnieje lub się powtarza.
        public static List<int> Values(ExpeditionDicePool pool, IReadOnlyList<int> indices)
        {
            var values = new List<int>();
            if (indices == null)
                return values;
            var seen = new HashSet<int>();
            foreach (int index in indices)
            {
                if (!pool.IsFree(index) || !seen.Add(index))
                    return null;
                values.Add(pool.Dice[index].Value);
            }
            return values;
        }

        // Najtańszy zestaw: jedna kość i para o najniższej wystarczającej wartości, a przy sumie najmniejsza
        // suma, która wystarcza (przy remisie mniej kości). null: pula nie wystarcza.
        public static List<int> Suggest(ExpeditionDicePool pool, DiceRequirement requirement)
        {
            switch (requirement.Kind)
            {
                case DiceRequirementKind.None: return new List<int>();
                case DiceRequirementKind.Single: return CheapestSingle(pool, requirement.Value);
                case DiceRequirementKind.Pair: return CheapestPair(pool, requirement.Value);
                default: return CheapestSum(pool, requirement.Value);
            }
        }

        public static bool CanReroll(GameState state, Expedition expedition, int dieIndex)
        {
            return expedition != null && state.Phase != Phase.Evening && expedition.PendingEvent != null
                && expedition.IsAwayOn(state.CurrentDay) && expedition.Dice.RerollsLeft > 0 && expedition.Dice.IsFree(dieIndex);
        }

        private static List<int> CheapestSingle(ExpeditionDicePool pool, int min)
        {
            int best = -1;
            for (int i = 0; i < pool.Dice.Count; i++)
            {
                if (pool.IsFree(i) && pool.Dice[i].Value >= min && (best < 0 || pool.Dice[i].Value < pool.Dice[best].Value))
                    best = i;
            }
            return best < 0 ? null : new List<int> { best };
        }

        private static List<int> CheapestPair(ExpeditionDicePool pool, int min)
        {
            List<int> best = null;
            for (int i = 0; i < pool.Dice.Count; i++)
            {
                int value = pool.Dice[i].Value;
                if (!pool.IsFree(i) || value < min || (best != null && value >= pool.Dice[best[0]].Value))
                    continue;
                for (int j = i + 1; j < pool.Dice.Count; j++)
                {
                    if (!pool.IsFree(j) || pool.Dice[j].Value != value)
                        continue;
                    best = new List<int> { i, j };
                    break;
                }
            }
            return best;
        }

        // Dla każdej osiągalnej sumy najmniejszy zestaw kości, który ją daje; wynik to najniższa suma od min w górę.
        private static List<int> CheapestSum(ExpeditionDicePool pool, int min)
        {
            int total = 0;
            for (int i = 0; i < pool.Dice.Count; i++)
                total += pool.IsFree(i) ? pool.Dice[i].Value : 0;
            if (total < min)
                return null;

            var sets = new List<int>[total + 1];
            sets[0] = new List<int>();
            for (int i = 0; i < pool.Dice.Count; i++)
            {
                if (!pool.IsFree(i))
                    continue;
                int value = pool.Dice[i].Value;
                for (int sum = total; sum >= value; sum--)
                {
                    List<int> without = sets[sum - value];
                    if (without != null && (sets[sum] == null || without.Count + 1 < sets[sum].Count))
                        sets[sum] = new List<int>(without) { i };
                }
            }
            for (int sum = min; sum <= total; sum++)
            {
                if (sets[sum] != null)
                    return sets[sum];
            }
            return null;
        }
    }
}
