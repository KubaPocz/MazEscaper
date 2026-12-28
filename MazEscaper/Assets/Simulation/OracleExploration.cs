using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: eksploracja ze ściągą (górna granica do balansu, nie dla gracza): bot zna cały labirynt
    /// i mapuje sektor najbliżej celu po prawdziwych przejściach. Cel: Komora, dopóki ma element, potem Wyjście.
    /// </summary>
    public class OracleExploration : IExplorationPolicy
    {
        public string Name
        {
            get { return "oracle"; }
        }

        public bool PreferOneDayTrips
        {
            get { return false; }
        }

        public double Priority(GameState state, Sector frontier)
        {
            Sector goal = Goal(state);
            if (goal == null)
                return 0;
            Dictionary<int, int> distances = LabyrinthRules.Distances(state.Labyrinth, from: goal.Id);
            return distances.TryGetValue(frontier.Id, out int distance) ? distance : double.MaxValue;
        }

        private static Sector Goal(GameState state)
        {
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.HasEscapeElement)
                return chamber;
            return EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
        }
    }
}
