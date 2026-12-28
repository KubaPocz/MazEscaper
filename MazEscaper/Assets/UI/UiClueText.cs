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
        private const int MaxMarkedSectors = 8;
        // Więcej sektorów nie wypisujemy z nazwy: widać je na mapie.
        private const int MaxListedSectors = 5;

        // Blok o każdym szukanym celu: co wiadomo i które strefy pasują.
        public static string Card(GameState state, List<Sector> goals)
        {
            return string.Join("\n\n", goals.ConvertAll(goal => GoalBlock(state, goal.Location)));
        }

        private static string GoalBlock(GameState state, SectorLocation goal)
        {
            List<Clue> clues = ClueRules.About(state, goal);
            var lines = new List<string> { $"<b>{(goal == SectorLocation.Exit ? "Wskazowki o Wyjsciu" : "Wskazowki o Komorze")}</b>" };
            // Bez wskazówki gracz wie o Wyjściu tylko, że leży w ostatnim kręgu; ze wskazówką o kręgu byłoby to samo dwa razy.
            if (goal == SectorLocation.Exit && !clues.Exists(clue => clue.Kind == ClueKind.Ring))
                lines.Add(Soft("Lezy w trzecim kregu."));
            foreach (Clue clue in clues)
                lines.Add(Soft(Sentence(ClueWords.Text(state.Labyrinth, clue))));
            lines.Add(clues.Count > 0
                ? UiText.Colored(UiColors.ClueHex, $"<b>{CandidatesText(ClueRules.Candidates(state, goal))}</b>")
                : UiStyle.Secondary("Szukaj punktow orientacyjnych i sladow."));
            return string.Join("\n", lines);
        }

        private static string Soft(string text)
        {
            return UiText.Colored(UiColors.SoftHex, text);
        }

        // Pełne zdanie: "Lezy w trzecim kregu.", "2 strefy od Posagu (2H)."
        public static string Sentence(string text)
        {
            return text.StartsWith("w ") ? $"Lezy {text}." : $"{char.ToUpperInvariant(text[0])}{text.Substring(1)}.";
        }

        public static string CandidatesText(List<Sector> candidates)
        {
            if (candidates.Count == 1)
                return $"Na pewno {candidates[0].Label}";
            string count = candidates.Count <= 4 ? $"Pasuja {candidates.Count} strefy" : $"Pasuje {candidates.Count} stref";
            return candidates.Count > MaxListedSectors ? count
                : $"{count}: {string.Join(", ", candidates.ConvertAll(sector => sector.Label))}";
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
                if (clues.Count > 0 && ClueRules.CanHold(goal.Location, sector) && clues.TrueForAll(clue => ClueRules.Fits(state.Labyrinth, clue, sector)))
                    goals.Add(goal.Location);
            }
            return goals;
        }

        // Cele do zaznaczenia na mapie. Wskazówka, która pasuje do prawie całego kręgu, zamalowałaby mapę i nic by nie mówiła.
        public static List<SectorLocation> MarkedGoals(GameState state, Sector sector)
        {
            return PossibleGoals(state, sector).FindAll(goal => ClueRules.Candidates(state, goal).Count <= MaxMarkedSectors);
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
