using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: losuje zagrożenia sektorów (HazardRules): wszystkich na początku gry i sektora, z którego wróciła wyprawa.
    /// Zmienia: Sector.HazardIds. Używane przez: GameState, ExpeditionSystem.
    /// </summary>
    public static class HazardSystem
    {
        public static void RollAll(GameState state, IRandom random)
        {
            foreach (Sector sector in state.Labyrinth.All)
                Roll(state, sector, random);
        }

        public static void Roll(GameState state, Sector sector, IRandom random)
        {
            sector.HazardIds.Clear();
            if (sector.IsBase)
                return;
            var candidates = new List<ExpeditionEventDefinition>();
            foreach (ExpeditionEventDefinition definition in state.Content.ExpeditionEvents)
            {
                if (HazardRules.IsHazard(definition))
                    candidates.Add(definition);
            }
            foreach (ExpeditionEventDefinition picked in ExpeditionEventRules.PickWeighted(random, candidates, sector.Threat,
                HazardRules.Count(state.Config, sector.Threat)))
                sector.HazardIds.Add(picked.Id);
        }
    }
}
