using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wskazówek (prototyp 2.0, Etap 5): co wskazówka mówi o sektorze, które sektory pasują do
    /// wszystkich wskazówek o celu i jakie nowe wskazówki jeszcze coś zawężą. Wartości liczą się z prawdziwego
    /// położenia celu, więc żadna wskazówka nie kłamie. Szukane cele: Komora, dopóki ma element, i Wyjście.
    /// Zmienia: nic. Używane przez: ClueSystem, LabyrinthGenerator (IsComplete), UI, BlindExploration.
    /// </summary>
    public static class ClueRules
    {
        private static readonly ClueKind[] AllKinds = { ClueKind.Distance, ClueKind.NorthSouth, ClueKind.EastWest, ClueKind.Border };

        // Wartość wskazówki tego rodzaju dla sektora position.
        public static int Measure(int mapSize, ClueKind kind, GridPosition reference, GridPosition position)
        {
            switch (kind)
            {
                case ClueKind.Distance: return GridDistance(reference, position);
                case ClueKind.NorthSouth: return Math.Sign(position.Y - reference.Y);
                case ClueKind.EastWest: return Math.Sign(position.X - reference.X);
                default:
                    return position.X == 0 || position.Y == 0 || position.X == mapSize - 1 || position.Y == mapSize - 1 ? 1 : 0;
            }
        }

        // Odległość w kratkach mapy, bez skosów (gracz policzy ją sam, nie znając przejść).
        public static int GridDistance(GridPosition a, GridPosition b)
        {
            return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        }

        public static bool Fits(int mapSize, Clue clue, GridPosition position)
        {
            return Measure(mapSize, clue.Kind, clue.Reference, position) == clue.Value;
        }

        // Cele, których gracz jeszcze szuka, najpilniejszy pierwszy: Komora z elementem, potem Wyjście.
        public static List<Sector> SearchedGoals(GameState state)
        {
            var goals = new List<Sector>();
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.HasEscapeElement && !chamber.IsKnown)
                goals.Add(chamber);
            Sector exit = EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
            if (exit != null && !exit.IsKnown)
                goals.Add(exit);
            return goals;
        }

        public static List<Clue> About(GameState state, SectorLocation goal)
        {
            return state.Clues.FindAll(clue => clue.Goal == goal);
        }

        // Nieznane sektory zgodne ze wszystkimi wskazówkami o celu (zmapowane odpadają: tam gracz już widzi, co jest).
        public static List<Sector> Candidates(GameState state, SectorLocation goal)
        {
            List<Clue> clues = About(state, goal);
            var candidates = new List<Sector>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!sector.IsKnown && clues.TrueForAll(clue => Fits(state.Labyrinth.Size, clue, sector.Position)))
                    candidates.Add(sector);
            }
            return candidates;
        }

        // Wskazówki o celu mierzone od references, które wykluczą choć jeden z pasujących dziś sektorów.
        public static List<Clue> Useful(GameState state, Sector goal, IEnumerable<GridPosition> references, bool fromLandmark)
        {
            List<Sector> candidates = Candidates(state, goal.Location);
            var useful = new List<Clue>();
            foreach (GridPosition reference in references)
            {
                foreach (ClueKind kind in AllKinds)
                {
                    // Brzeg nie zależy od punktu odniesienia, a Wyjście z zasady leży na brzegu.
                    if (kind == ClueKind.Border && (goal.Location == SectorLocation.Exit || reference != state.Labyrinth.BasePosition))
                        continue;
                    var clue = new Clue(state.CurrentDay, goal.Location, kind, reference,
                        Measure(state.Labyrinth.Size, kind, reference, goal.Position), fromLandmark);
                    if (candidates.Exists(sector => !Fits(state.Labyrinth.Size, clue, sector.Position)))
                        useful.Add(clue);
                }
            }
            return useful;
        }

        // Punkty odniesienia, które gracz zna: baza i zmapowane punkty orientacyjne.
        public static List<GridPosition> KnownReferences(Labyrinth labyrinth)
        {
            return References(labyrinth, sector => sector.IsKnown);
        }

        // Czy komplet wskazówek o celu (od bazy i wszystkich punktów orientacyjnych) wskazuje dokładnie jeden sektor.
        public static bool IsComplete(Labyrinth labyrinth, Sector goal)
        {
            List<GridPosition> references = References(labyrinth, sector => true);
            foreach (Sector sector in labyrinth.All)
            {
                if (sector == goal || sector.IsBase)
                    continue;
                bool same = references.TrueForAll(reference => Array.TrueForAll(AllKinds, kind =>
                    kind == ClueKind.Border && goal.Location == SectorLocation.Exit
                    || Measure(labyrinth.Size, kind, reference, sector.Position) == Measure(labyrinth.Size, kind, reference, goal.Position)));
                if (same)
                    return false;
            }
            return true;
        }

        private static List<GridPosition> References(Labyrinth labyrinth, Predicate<Sector> allowed)
        {
            var references = new List<GridPosition> { labyrinth.BasePosition };
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.Landmark != Landmark.None && allowed(sector))
                    references.Add(sector.Position);
            }
            return references;
        }
    }
}
