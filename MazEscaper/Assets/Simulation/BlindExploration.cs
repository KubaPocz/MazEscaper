using System;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: eksploracja z wiedzą gracza. Komory nie widać, więc w głąb labiryntu (najdłuższa znana droga,
    /// Komora leży najdalej od bazy). Gdy Wyjście jest otwarte i widoczne na mapie, w jego stronę
    /// (odległość w kratkach, bo przejść poza mapą nie widać).
    /// </summary>
    public class BlindExploration : IExplorationPolicy
    {
        public string Name
        {
            get { return "blind"; }
        }

        public bool PreferOneDayTrips
        {
            get { return true; }
        }

        public double Priority(GameState state, Sector frontier)
        {
            Sector exit = EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
            if (exit != null && EscapeRules.IsLocationVisible(state, exit))
                return Math.Abs(exit.Position.X - frontier.Position.X) + Math.Abs(exit.Position.Y - frontier.Position.Y);
            return -(LabyrinthRules.KnownPathLength(state.Labyrinth, frontier.Position) ?? 0);
        }
    }
}
