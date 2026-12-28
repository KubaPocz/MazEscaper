using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły stresu osadnika (prototyp 2.0, Etap 3). Skala 0..MaxStress procent, wszystkie zmiany są przewidywalne
    /// (bez losowania), więc ta sama reguła służy wieczorowi (StressSystem) i podpowiedzi na ekranie.
    /// Skutki: od StressPipPenaltyMin -StressPipPenalty oczek na kościach, od StressFearMin Strach (nie idzie na wyprawę),
    /// a dwie osoby od ConflictStressMin w osadzie kłócą się (ConflictRules).
    /// Zmienia: nic. Używane przez: StressSystem, DiceRules, ExpeditionRules, widoki, bot.
    /// </summary>
    public static class StressRules
    {
        public static int PipPenalty(GameConfig config, Resident resident)
        {
            return resident.Stress >= config.StressPipPenaltyMin ? config.StressPipPenalty : 0;
        }

        // Strach: osadnik pracuje w osadzie, ale nie wejdzie do labiryntu.
        public static bool IsAfraid(GameConfig config, Resident resident)
        {
            return resident.Stress >= config.StressFearMin;
        }

        // Nie w formie: zmęczenie albo stres, który już szkodzi. Taka osoba rani się przy zagrożeniu, na którym się nie zna
        // (ExpeditionEventRules.WoundsActor), więc liczy się, czy ekipa jest wypoczęta.
        public static bool IsStrained(GameConfig config, Resident resident)
        {
            return PipPenalty(config, resident) > 0 || StatusRules.Has(resident, StatusIds.Fatigue)
                || StatusRules.Has(resident, StatusIds.Exhaustion);
        }

        // Stres po zastosowaniu wszystkich przyczyn naraz (suma, dopiero potem granice skali),
        // więc kolejność przyczyn nie ma znaczenia.
        public static int After(GameConfig config, int stress, IEnumerable<StressFactor> factors)
        {
            int total = stress;
            foreach (StressFactor factor in factors)
                total += factor.Delta;
            return Math.Max(0, Math.Min(config.MaxStress, total));
        }

        // Co zmieni stres osoby w osadzie dziś wieczorem przy tym planie i raporcie.
        // Ekipa w labiryncie: puste (jej wieczór rozlicza ExpeditionSystem).
        public static List<StressFactor> Evening(GameState state, Resident resident, EveningReport report)
        {
            var factors = new List<StressFactor>();
            if (ExpeditionRules.IsAwayToday(state, resident.Id))
                return factors;
            GameConfig config = state.Config;
            // Głód i pragnienie tego samego wieczoru to jeden brak, nie dwa.
            if (Contains(report.HungryResidentIds, resident.Id) || Contains(report.ThirstyResidentIds, resident.Id))
                factors.Add(new StressFactor(StressReason.Shortage, config.StressFromShortage));
            else if (report.Portion == FoodPortion.Modest)
                factors.Add(new StressFactor(StressReason.ModestPortion, PortionRules.StressDelta(config, report.Portion)));
            else
                factors.Add(new StressFactor(StressReason.QuietNight, -config.StressReliefQuietNight));
            if (report.Portion == FoodPortion.Lavish && !Contains(report.HungryResidentIds, resident.Id))
                factors.Add(new StressFactor(StressReason.LavishPortion, PortionRules.StressDelta(config, report.Portion)));
            if (ActivityRules.IsDayOff(state, resident.Id))
                factors.Add(new StressFactor(StressReason.DayOff, -SettlementUpgradeRules.DayOffRelief(state)));
            int campfire = ActionRelief(state);
            if (campfire > 0)
                factors.Add(new StressFactor(StressReason.Campfire, -campfire));
            int talk = TalkRules.Relief(state, resident);
            if (talk > 0)
                factors.Add(new StressFactor(StressReason.Talk, -talk));
            return factors;
        }

        // Ulga dla całej osady z czynności, na których leży dziś kość (Ognisko).
        public static int ActionRelief(GameState state)
        {
            int relief = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind != ActionKind.Talk && state.Assignments.DiceOn(action.Id) > 0)
                    relief += action.StressRelief;
            }
            return relief;
        }

        // Dzień w labiryncie: w większej ekipie każdemu jest raźniej, a wyściełane przedmioty (Płótno) dają ulgę.
        public static int LabyrinthDay(GameConfig config, int crewSize, int equipmentRelief = 0)
        {
            int extra = Math.Max(0, crewSize - config.MinCrewSize);
            return Math.Max(0, config.StressFromLabyrinthDay - extra * config.StressLessPerExtraMember - equipmentRelief);
        }

        // Noc w labiryncie: w sektorze o wysokim zagrożeniu gorsza.
        public static StressFactor LabyrinthNight(GameState state, GridPosition target)
        {
            return IsDangerousNight(state, target)
                ? new StressFactor(StressReason.DangerousNight, state.Config.StressFromDangerousNight)
                : new StressFactor(StressReason.LabyrinthNight, state.Config.StressFromLabyrinthNight);
        }

        public static bool IsDangerousNight(GameState state, GridPosition target)
        {
            return state.Labyrinth.Get(target).Threat == ThreatLevel.High;
        }

        private static bool Contains(IReadOnlyList<int> ids, int id)
        {
            foreach (int value in ids)
            {
                if (value == id)
                    return true;
            }
            return false;
        }
    }
}
