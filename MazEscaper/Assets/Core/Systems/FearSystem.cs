using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: nadaje Strach (GDD 5.8) z szansą FearRules.ChancePercent: po śmierci towarzysza (każdemu żyjącemu)
    /// i po nocy ekipy w sektorze o wysokim zagrożeniu (członkom ekipy). Strach nie jest statusem z czynności
    /// (bez okresu ochronnego); jego nadanie obniża morale (StatusDefinition.MoraleLossOnGrant).
    /// Zmienia: statusy mieszkańców, przez StatusSystem także morale i EventLog.
    /// Używane przez: MortalitySystem.Kill, ExpeditionSystem (nocleg).
    /// </summary>
    public static class FearSystem
    {
        public static void Roll(GameState state, IEnumerable<Resident> residents, int basePercent)
        {
            StatusDefinition fear = state.Content.FindStatus(StatusIds.Fear);
            if (fear == null || basePercent <= 0)
                return;
            float chance = FearRules.ChancePercent(state, basePercent) / 100f;
            foreach (Resident resident in new List<Resident>(residents))
            {
                if (StatusRules.CanReceive(state, resident, fear, false) && state.Random.Chance(chance))
                    StatusSystem.Grant(state, resident, fear, false);
            }
        }
    }
}
