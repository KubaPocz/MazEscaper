using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty wskazówek (prototyp 2.0, Etap 5): karta "Wskazowki", oznaczenia pasujących sektorów i punktów
    /// orientacyjnych na mapie. Treść pojedynczej wskazówki daje ClueWords (ta sama co w dzienniku).
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiClueText
    {
        // Więcej sektorów nie wypisujemy z nazwy: widać je na mapie.
        private const int MaxListedSectors = 4;

        public static string Card(GameState state, List<Sector> goals)
        {
            var blocks = new List<string>();
            foreach (Sector goal in goals)
            {
                List<Clue> clues = ClueRules.About(state, goal.Location);
                if (clues.Count > 0)
                    blocks.Add(GoalBlock(state, goal.Location, clues));
            }
            if (blocks.Count == 0)
                return UiStyle.Secondary("Mapuj sektory: punkty orientacyjne i slady powiedza, gdzie lezy Komora i Wyjscie.");
            return string.Join("\n\n", blocks);
        }

        private static string GoalBlock(GameState state, SectorLocation goal, List<Clue> clues)
        {
            var lines = new List<string> { $"<b>{ClueWords.Goal(goal)}</b>: {CandidatesText(ClueRules.Candidates(state, goal))}" };
            foreach (Clue clue in clues)
                lines.Add(UiStyle.Secondary("- " + ClueWords.Text(state.Labyrinth, clue)));
            return string.Join("\n", lines);
        }

        private static string CandidatesText(List<Sector> candidates)
        {
            if (candidates.Count == 1)
                return $"na pewno <b>{candidates[0].Label}</b>";
            if (candidates.Count > MaxListedSectors)
                return $"pasuje {candidates.Count} sektorow";
            var labels = new List<string>();
            foreach (Sector sector in candidates)
                labels.Add(sector.Label);
            return "jeden z " + string.Join(", ", labels);
        }

        // Cele, które według wskazówek mogą leżeć w tym sektorze (bez wskazówek nic nie zaznaczamy).
        public static List<SectorLocation> PossibleGoals(GameState state, Sector sector)
        {
            var goals = new List<SectorLocation>();
            if (sector.IsKnown)
                return goals;
            foreach (Sector goal in ClueRules.SearchedGoals(state))
            {
                List<Clue> clues = ClueRules.About(state, goal.Location);
                if (clues.Count > 0 && clues.TrueForAll(clue => ClueRules.Fits(state.Labyrinth.Size, clue, sector.Position)))
                    goals.Add(goal.Location);
            }
            return goals;
        }

        // Do komórki mapy: "Komora?" i "Wyjscie?" w osobnych liniach; bez pytajnika, gdy pasuje już tylko ten sektor.
        public static string PossibleMarks(GameState state, IEnumerable<SectorLocation> goals)
        {
            var marks = new List<string>();
            foreach (SectorLocation goal in goals)
            {
                string doubt = ClueRules.Candidates(state, goal).Count > 1 ? "?" : "";
                marks.Add($"<b>{(goal == SectorLocation.Exit ? "Wyjscie" : "Komora")}{doubt}</b>");
            }
            return string.Join("\n", marks);
        }

        public static string PossibleTooltip(IEnumerable<SectorLocation> goals)
        {
            var names = new List<string>();
            foreach (SectorLocation goal in goals)
                names.Add(ClueWords.Goal(goal));
            return $"Pasuje do wszystkich wskazowek: <b>{string.Join(", ", names)}</b>.";
        }
    }
}
