using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: eksploracja z wiedzą gracza (model rozsądnego gracza do balansu). Komory nie widać, więc w głąb
    /// labiryntu (najdłuższa znana droga), także wyprawami z noclegiem: z symulacji to najlepsza strategia
    /// bez wiedzy (wszerz, najpierw wyprawy jednodniowe, dawała ponad dwa razy mniej wygranych).
    /// Gdy są wskazówki o szukanym celu: tam, gdzie najbliżej (w sektorach, licząc przez ściany) do pasującego sektora, przy remisie głębiej.
    /// </summary>
    public class BlindExploration : IExplorationPolicy
    {
        private const double DepthTieBreak = 0.01;

        public string Name
        {
            get { return "blind"; }
        }

        public bool PreferOneDayTrips
        {
            get { return false; }
        }

        public double Priority(GameState state, Sector frontier)
        {
            int depth = LabyrinthRules.KnownPathLength(state.Labyrinth, frontier.Id) ?? 0;
            List<Sector> goals = ClueRules.SearchedGoals(state);
            if (goals.Count == 0 || ClueRules.About(state, goals[0].Location).Count == 0)
                return -depth;
            int nearest = int.MaxValue;
            foreach (Sector candidate in ClueRules.Candidates(state, goals[0].Location))
                nearest = Math.Min(nearest, state.Labyrinth.WallDistance(frontier.Id, candidate.Id));
            return nearest - depth * DepthTieBreak;
        }
    }
}
