using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: losuje, co leży w Skrytce rzemieślnika (GDD 7.4): jeden schemat przedmiotu i jeden części, żeby wybór był między
    /// różnymi rzeczami; gdy jednego rodzaju zabraknie, oba są z drugiego.
    /// Zmienia: tylko stan generatora losowego. Używane przez: ExpeditionEventSystem.
    /// </summary>
    public static class SchematicSystem
    {
        public static List<Schematic> RollOffers(GameState state)
        {
            List<Schematic> pool = SchematicRules.Available(state);
            var offers = new List<Schematic>();
            Take(state.Random, pool, offers, pool.FindAll(schematic => schematic.Kind == SchematicKind.Item));
            Take(state.Random, pool, offers, pool.FindAll(schematic => schematic.Kind == SchematicKind.Part));
            while (offers.Count < SchematicRules.OffersPerStash && pool.Count > 0)
                Take(state.Random, pool, offers, pool);
            return offers;
        }

        private static void Take(IRandom random, List<Schematic> pool, List<Schematic> offers, List<Schematic> from)
        {
            if (from.Count == 0)
                return;
            Schematic picked = from[random.NextInt(0, from.Count)];
            offers.Add(picked);
            pool.Remove(picked);
        }
    }
}
