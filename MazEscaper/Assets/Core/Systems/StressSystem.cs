using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: jedyne miejsce, które zmienia stres osadników (prototyp 2.0, Etap 3). Bez losowania.
    /// Evening: braki, dzień wolny i Ognisko osób w osadzie, rozliczone razem. Apply: pojedyncze źródła
    /// (dzień, noc, zdarzenia i brak zapasów w labiryncie, śmierć towarzysza).
    /// Zmienia: Resident.Stress, GameState.RecentStressChanges, EventLog.
    /// Używane przez: EveningPhaseSystem, ExpeditionSystem, ExpeditionEventSystem, MortalitySystem.
    /// </summary>
    public static class StressSystem
    {
        public static void Evening(GameState state, EveningReport report)
        {
            foreach (Resident resident in state.Residents)
                Apply(state, resident, StressRules.Evening(state, resident, report));
        }

        public static void Apply(GameState state, Resident resident, StressReason reason, int delta)
        {
            Apply(state, resident, new[] { new StressFactor(reason, delta) });
        }

        public static void Apply(GameState state, Resident resident, IReadOnlyList<StressFactor> factors)
        {
            GameConfig config = state.Config;
            int before = resident.Stress;
            int after = StressRules.After(config, before, factors);
            if (after == before)
                return;
            bool wasAfraid = StressRules.IsAfraid(config, resident);
            resident.Stress = after;

            var reasons = new List<StressReason>();
            foreach (StressFactor factor in factors)
                reasons.Add(factor.Reason);
            state.RecentStressChanges.Add(new StressChange(resident.Id, before, after, reasons));

            string fear = !wasAfraid && StressRules.IsAfraid(config, resident) ? " Strach: nie pojdzie na wyprawe." : "";
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: stres {before}% -> {after}%.{fear}");
        }
    }
}
