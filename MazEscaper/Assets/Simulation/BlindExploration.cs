using System;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: eksploracja z wiedzą gracza (model rozsądnego gracza do balansu). Komory nie widać, więc w głąb
    /// labiryntu (najdłuższa znana droga), także wyprawami z noclegiem: z symulacji to najlepsza strategia
    /// bez wiedzy (wszerz, najpierw wyprawy jednodniowe, dawała ponad dwa razy mniej wygranych).
    /// Gdy Wyjście jest otwarte i widoczne na mapie, w jego stronę (odległość w kratkach, przejść poza mapą nie widać).
    /// </summary>
    public class BlindExploration : IExplorationPolicy
    {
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
            Sector exit = EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
            if (exit != null && EscapeRules.IsLocationVisible(state, exit))
                return Math.Abs(exit.Position.X - frontier.Position.X) + Math.Abs(exit.Position.Y - frontier.Position.Y);
            return -(LabyrinthRules.KnownPathLength(state.Labyrinth, frontier.Position) ?? 0);
        }
    }
}
