using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: składa treść Dziennika (GDD 10.1): cele ze wskazówkami, pragnienia i kartki poprzedniej osady.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: JournalView, DiaryPageView.
    /// </summary>
    public static class JournalBuilder
    {
        public static List<GoalCard> Goals(GameState state)
        {
            var cards = new List<GoalCard>();
            foreach (SectorLocation goal in new[] { SectorLocation.MechanismChamber, SectorLocation.Exit })
            {
                Sector sector = EscapeRules.Find(state.Labyrinth, goal);
                if (sector != null)
                    cards.Add(sector.IsKnown ? Located(state, sector) : Searched(state, goal));
            }
            return cards;
        }

        public static GoalCard Located(GameState state, Sector sector)
        {
            var card = new GoalCard { IconId = Icon(sector.Location), Title = Name(sector.Location), Count = sector.Label, SectorId = sector.Id };
            string next = sector.Location == SectorLocation.Exit
                ? EscapeRules.IsExitOpen(state) ? "Jest otwarte: można ruszać." : "Otworzy je element z Komory."
                : sector.HasEscapeElement ? "Element ucieczki dalej tam jest." : "Element ucieczki jest już w osadzie.";
            card.Lines.Add(($"Strefa {sector.Label}. {next}", ""));
            return card;
        }

        private static GoalCard Searched(GameState state, SectorLocation goal)
        {
            var card = new GoalCard { IconId = Icon(goal), Title = Name(goal), Count = UiClueText.HasLead(state, goal) ? UiClueText.ZoneCount(ClueRules.Candidates(state, goal).Count) : "" };
            List<Clue> clues = ClueRules.About(state, goal);
            // Bez wskazówki o kręgu gracz i tak wie, że Wyjście leży w ostatnim.
            if (goal == SectorLocation.Exit && !clues.Exists(clue => clue.Kind == ClueKind.Ring))
                card.Lines.Add(("Leży w trzecim kręgu.", ""));
            foreach (Clue clue in clues)
                card.Lines.Add((UiClueText.Sentence(ClueWords.Text(state.Labyrinth, clue)), $"{(clue.FromLandmark ? "kartka" : "ślad")}, dzień {clue.Day}"));
            card.Summary = UiClueText.HasLead(state, goal)
                ? UiText.Colored(UiColors.ClueHex, $"<b>{UiClueText.CandidatesText(ClueRules.Candidates(state, goal))}</b>")
                    + (goal == SectorLocation.Exit ? " " + UiClueText.EscapeNote(state) : "")
                : UiText.Colored(UiColors.MutedHex, "Potrzeba wskazówek. Szukaj punktów orientacyjnych i śladów.");
            return card;
        }

        private static string Icon(SectorLocation goal)
        {
            return goal == SectorLocation.Exit ? "escape" : "wish";
        }

        private static string Name(SectorLocation goal)
        {
            return goal == SectorLocation.Exit ? "Wyjście" : "Komora";
        }

        public static List<WishLine> Wishes(GameState state)
        {
            var lines = new List<WishLine>();
            foreach (Resident resident in state.Residents)
            {
                if (resident.Wish != null)
                    lines.Add(new WishLine { Portrait = UiPortraits.Of(state, resident.Id), Name = resident.Name, Wish = WishWords.Description(resident.Wish).TrimEnd('.'), Progress = UiWishText.Progress(resident.Wish) });
            }
            return lines;
        }

        // Znalezione w kolejności dni wpisu, a po nich puste miejsca.
        public static List<PageEntry> Pages(GameState state)
        {
            var entries = new List<PageEntry>();
            foreach (DiaryPageDefinition page in InOrder(state.Content))
            {
                if (Found(state, page.Landmark) != null)
                    entries.Add(new PageEntry { Landmark = page.Landmark, Number = entries.Count + 1, Title = $"Dzień {page.WrittenDay}", Note = ClueWords.Name(page.Landmark) });
            }
            while (entries.Count < state.Content.Pages.Count)
                entries.Add(new PageEntry { Title = "Nieznana kartka", Note = "leży gdzieś w labiryncie" });
            return entries;
        }

        public static string PagesCaption(GameState state)
        {
            string count = $"{state.Pages.Count} z {state.Content.Pages.Count}";
            return count;
        }

        public static DiaryPageDetails Page(GameState state, Landmark landmark)
        {
            FoundPage found = Found(state, landmark);
            DiaryPageDefinition page = state.Content.FindPage(landmark);
            Sector sector = null;
            foreach (Sector candidate in state.Labyrinth.All)
            {
                if (candidate.Landmark == landmark)
                    sector = candidate;
            }
            var details = new DiaryPageDetails
            {
                Zone = $"Strefa {sector.Label}",
                Title = ClueWords.Name(landmark),
                Caption = $"Kartka z zeszytu, dzień {page.WrittenDay}",
                Text = $"{DiaryWords.Text(state.Labyrinth, page, found.Clue)}\n<b>{page.Author}</b>",
                ClueTitle = found.Clue != null
                    ? $"Nowa wskazówka: {Name(found.Clue.Goal)} leży {ClueWords.Text(state.Labyrinth, found.Clue)}" : "Bez nowej wskazówki",
                ClueNote = found.Clue != null ? CandidatesNote(found) : "O drodze wiecie już wszystko, co mówi ta kartka.",
                CountText = $"{state.Pages.Count} z {state.Content.Pages.Count} kartek",
                SectorId = sector.Id,
                IsNew = !found.IsRead
            };
            foreach (DiaryPageDefinition other in InOrder(state.Content))
                details.Collection.Add(Found(state, other.Landmark) != null);
            return details;
        }

        private static string CandidatesNote(FoundPage page)
        {
            int left = page.CandidatesAfter;
            string zones = left == 1 ? "Na mapie została 1 pasująca strefa" : left <= 4 ? $"Na mapie zostały {left} pasujące strefy"
                : $"Na mapie zostało {left} pasujących stref";
            return $"{zones} zamiast {page.CandidatesBefore}.";
        }

        private static FoundPage Found(GameState state, Landmark landmark)
        {
            return state.Pages.Find(page => page.Landmark == landmark);
        }

        private static List<DiaryPageDefinition> InOrder(GameContent content)
        {
            var pages = new List<DiaryPageDefinition>(content.Pages);
            pages.Sort((a, b) => a.WrittenDay.CompareTo(b.WrittenDay));
            return pages;
        }
    }
}
