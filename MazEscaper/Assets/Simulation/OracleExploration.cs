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
            Dictionary<GridPosition, int> distances = DistancesTo(state.Labyrinth, goal.Position);
            return distances.TryGetValue(frontier.Position, out int distance) ? distance : double.MaxValue;
        }

        private static Sector Goal(GameState state)
        {
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.HasEscapeElement)
                return chamber;
            return EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
        }

        // BFS po wszystkich przejściach (także niewidocznych dla gracza).
        private static Dictionary<GridPosition, int> DistancesTo(Labyrinth labyrinth, GridPosition goal)
        {
            var distances = new Dictionary<GridPosition, int> { [goal] = 0 };
            var queue = new Queue<GridPosition>();
            queue.Enqueue(goal);
            while (queue.Count > 0)
            {
                GridPosition current = queue.Dequeue();
                foreach (Direction direction in labyrinth.Get(current).Passages)
                {
                    GridPosition next = current.Step(direction);
                    if (!labyrinth.Contains(next) || distances.ContainsKey(next))
                        continue;
                    distances[next] = distances[current] + 1;
                    queue.Enqueue(next);
                }
            }
            return distances;
        }
    }
}
