using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wskazówek (GDD 6.3): co wskazówka mówi o sektorze, które sektory pasują do wszystkich wskazówek
    /// o celu i jakie nowe wskazówki jeszcze coś zawężą. Wartości liczą się z prawdziwego położenia celu,
    /// więc żadna wskazówka nie kłamie. Szukane cele: Komora, dopóki ma element, i Wyjście.
    /// Zmienia: nic. Używane przez: ClueSystem, LabyrinthGenerator (IsComplete), UI, BlindExploration.
    /// </summary>
    public static class ClueRules
    {
        private static readonly ClueKind[] AllKinds = { ClueKind.Ring, ClueKind.Distance, ClueKind.Side };

        // Wartość wskazówki tego rodzaju dla sektora.
        public static int Measure(Labyrinth labyrinth, ClueKind kind, int reference, Sector sector)
        {
            switch (kind)
            {
                case ClueKind.Ring: return sector.Shape.OuterRing;
                case ClueKind.Distance: return labyrinth.WallDistance(reference, sector.Id);
                default: return RingGeometry.Turn(labyrinth.Get(reference).Shape.MidAngle, sector.Shape.MidAngle) >= 0 ? 1 : -1;
            }
        }

        public static bool Fits(Labyrinth labyrinth, Clue clue, Sector sector)
        {
            return clue.Kind == ClueKind.Ring
                ? sector.Shape.IsInRing(clue.Value)
                : Measure(labyrinth, clue.Kind, clue.Reference, sector) == clue.Value;
        }

        // Gdzie cel w ogóle może leżeć: Wyjście zawsze w ostatnim kręgu (GDD 8.1), gracz wie to od początku.
        public static bool CanHold(SectorLocation goal, Sector sector)
        {
            return !sector.IsBase && (goal != SectorLocation.Exit || sector.Shape.OuterRing == RingGeometry.RingCount);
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
                if (!sector.IsKnown && CanHold(goal, sector) && clues.TrueForAll(clue => Fits(state.Labyrinth, clue, sector)))
                    candidates.Add(sector);
            }
            return candidates;
        }

        // Wskazówki o celu mierzone od references, które wykluczą choć jeden z pasujących dziś sektorów.
        public static List<Clue> Useful(GameState state, Sector goal, IEnumerable<int> references, bool fromLandmark)
        {
            List<Sector> candidates = Candidates(state, goal.Location);
            return About(state.Labyrinth, state.CurrentDay, goal, references, fromLandmark)
                .FindAll(clue => candidates.Exists(sector => !Fits(state.Labyrinth, clue, sector)));
        }

        // Punkty odniesienia, które gracz zna: osada i zmapowane punkty orientacyjne.
        public static List<int> KnownReferences(Labyrinth labyrinth)
        {
            return References(labyrinth, sector => sector.IsKnown);
        }

        // Czy komplet wskazówek o celu (od osady i wszystkich punktów orientacyjnych) wskazuje dokładnie jeden sektor.
        public static bool IsComplete(Labyrinth labyrinth, Sector goal)
        {
            List<Clue> clues = About(labyrinth, 0, goal, References(labyrinth, sector => true), false);
            foreach (Sector sector in labyrinth.All)
            {
                if (sector != goal && CanHold(goal.Location, sector) && clues.TrueForAll(clue => Fits(labyrinth, clue, sector)))
                    return false;
            }
            return true;
        }

        // Wszystkie prawdziwe wskazówki o celu od podanych punktów. Krąg nie zależy od punktu, a osada leży w środku, więc nie ma stron.
        private static List<Clue> About(Labyrinth labyrinth, int day, Sector goal, IEnumerable<int> references, bool fromLandmark)
        {
            var clues = new List<Clue>();
            foreach (int reference in references)
            {
                foreach (ClueKind kind in AllKinds)
                {
                    bool fromBase = reference == Sector.BaseId;
                    if (kind == ClueKind.Ring && !fromBase || kind == ClueKind.Side && fromBase)
                        continue;
                    clues.Add(new Clue(day, goal.Location, kind, reference, Measure(labyrinth, kind, reference, goal), fromLandmark));
                }
            }
            return clues;
        }

        private static List<int> References(Labyrinth labyrinth, Predicate<Sector> allowed)
        {
            var references = new List<int> { Sector.BaseId };
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.Landmark != Landmark.None && allowed(sector))
                    references.Add(sector.Id);
            }
            return references;
        }
    }
}
