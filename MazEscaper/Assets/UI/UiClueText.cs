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
        private const int MaxListedSectors = 5;

        private static string GoalBlock(GameState state, SectorLocation goal)
        {
            List<Clue> clues = ClueRules.About(state, goal);
            var lines = new List<string> { $"<b>{(goal == SectorLocation.Exit ? "Wskazówki o Wyjściu" : "Wskazówki o Komorze")}</b>" };
            // Bez wskazówki gracz wie o Wyjściu tylko, że leży w ostatnim kręgu; ze wskazówką o kręgu byłoby to samo dwa razy.
            if (goal == SectorLocation.Exit && !clues.Exists(clue => clue.Kind == ClueKind.Ring))
                lines.Add(Soft("Leży w trzecim kręgu."));
            foreach (Clue clue in clues)
                lines.Add(Soft(Sentence(ClueWords.Text(state.Labyrinth, clue))));
            lines.Add(HasLead(state, goal)
                ? UiText.Colored(UiColors.ClueHex, $"<b>{CandidatesText(ClueRules.Candidates(state, goal))}</b>")
                : UiStyle.Secondary("Szukaj punktów orientacyjnych i śladów."));
            string shortcut = goal == SectorLocation.Exit ? EscapeNote(state) : "";
            if (shortcut.Length > 0)
                lines.Add(shortcut);
            return string.Join("\n", lines);
        }

        // Gdy miejsce Wyjścia wynika już ze wskazówek: że nie trzeba go mapować. Inaczej puste.
        public static string EscapeNote(GameState state)
        {
            Sector exit = EscapeRules.LocatedExit(state);
            if (exit == null || exit.IsKnown)
                return "";
            return EscapeRules.IsExitOpen(state)
                ? "Nie trzeba go mapować: cała osada może uciekać."
                : "Nie trzeba go mapować: wystarczy element z Komory.";
        }

        private static string Soft(string text)
        {
            return UiText.Colored(UiColors.SoftHex, text);
        }

        // Wszystko o jednym celu do okna Labiryntu; o znanym już celu to samo, co w Dzienniku.
        public static string About(GameState state, SectorLocation goal)
        {
            Sector sector = EscapeRules.Find(state.Labyrinth, goal);
            if (sector == null)
                return "";
            return sector.IsKnown ? $"<b>{(goal == SectorLocation.Exit ? "Wyjście" : "Komora")}</b>\n{Soft(JournalBuilder.Located(state, sector).Lines[0].Text)}" : GoalBlock(state, goal);
        }

        // Pełne zdanie: "Lezy w trzecim kregu.", "2 strefy od Posagu (2H)."
        public static string Sentence(string text)
        {
            return text.StartsWith("w ") ? $"Leży {text}." : UiText.Capitalized(text) + ".";
        }

        public static string CandidatesText(List<Sector> candidates)
        {
            if (candidates.Count == 1)
                return $"Na pewno {candidates[0].Label}";
            string count = candidates.Count <= 4 ? $"Pasują {candidates.Count} strefy" : $"Pasuje {candidates.Count} stref";
            return candidates.Count > MaxListedSectors ? count
                : $"{count}: {string.Join(", ", candidates.ConvertAll(sector => sector.Label))}";
        }

        // "1 strefa", "3 strefy", "12 stref"
        public static string ZoneCount(int count)
        {
            return count == 1 ? "1 strefa" : count <= 4 ? $"{count} strefy" : $"{count} stref";
        }

        // Czy gracz ma już trop: wskazówkę albo jedyny możliwy sektor (reszta jest zmapowana). Bez tropu nic nie zaznaczamy.
        public static bool HasLead(GameState state, SectorLocation goal)
        {
            return ClueRules.About(state, goal).Count > 0 || ClueRules.Candidates(state, goal).Count == 1;
        }

        // Cele, które według wskazówek mogą leżeć w tym sektorze. Mapa zaznacza wszystkie, także gdy pasuje wiele stref:
        // ma się zgadzać z listą na karcie wskazówek.
        public static List<SectorLocation> PossibleGoals(GameState state, Sector sector)
        {
            var goals = new List<SectorLocation>();
            if (sector.IsKnown)
                return goals;
            foreach (Sector goal in ClueRules.SearchedGoals(state))
            {
                if (HasLead(state, goal.Location) && ClueRules.Candidates(state, goal.Location).Contains(sector))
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
                marks.Add($"<b>{(goal == SectorLocation.Exit ? "Wyjście" : "Komora")}{doubt}</b>");
            }
            return string.Join("\n", marks);
        }

        public static string PossibleTooltip(IEnumerable<SectorLocation> goals)
        {
            var names = new List<string>();
            foreach (SectorLocation goal in goals)
                names.Add(ClueWords.Goal(goal));
            return $"Pasuje do wszystkich wskazówek: <b>{string.Join(", ", names)}</b>.";
        }
    }
}
