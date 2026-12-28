using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: treść ekranu końca gry (GDD 8.3): wynik, oś dni, los każdej osoby, liczby i to, czego gracz jeszcze nie odkrył
    /// (wygrana) albo co przesądziło (przegrana). Zmienia: nic. Używane przez: EndingView.
    /// </summary>
    public static class EndingBuilder
    {
        // Więcej nazw nie wypisujemy: reszta to "i jeszcze N".
        private const int MaxNamedHazards = 4;

        public static EndingDetails Build(GameState state, DiscoveryCodex codex)
        {
            bool escaped = state.Outcome == GameOutcome.Escaped;
            var details = new EndingDetails
            {
                IconId = escaped ? "escape" : state.Outcome == GameOutcome.AllDead ? "fallen" : "closed",
                Tone = escaped ? EndingTone.Good : EndingTone.Danger,
                Title = escaped ? $"Ucieczka w {state.CurrentDay}. dniu" : state.Outcome == GameOutcome.AllDead ? "Osada opustoszała" : "Labirynt się zamknął",
                Subtitle = Subtitle(state),
                Timeline = TimelineBuilder.Build(state),
                People = People(state),
                LessonsTitle = escaped ? "Czego jeszcze nie odkryliście" : "Co przesadziło",
                Lessons = string.Join("\n", escaped ? Undiscovered(state, codex) : Causes(state)),
                AgainLabel = escaped ? "Nowa gra" : "Spróbuj jeszcze raz"
            };
            AddNumbers(state, details);
            return details;
        }

        public static string NameOf(GameState state, int? residentId)
        {
            foreach (Resident resident in state.Residents)
            {
                if (resident.Id == residentId)
                    return resident.Name;
            }
            return state.Fallen.Find(fallen => fallen.Id == residentId)?.Name ?? "";
        }

        // ---------- naglowek ----------

        private static string Subtitle(GameState state)
        {
            if (state.Outcome == GameOutcome.Escaped)
            {
                int left = state.ClosingDaysLeft;
                string time = left <= 0 ? "To był ostatni dzień przed zamknięciem labiryntu."
                    : $"Do zamknięcia labiryntu {(left == 1 ? "został 1 dzień" : $"zostało {left} dni")}.";
                return $"{PeopleCount(state.Residents.Count)} za bramą. {time}";
            }
            return state.Outcome == GameOutcome.AllDead ? $"Dzień {state.CurrentDay}. Nikt nie przeżył. {WhatWasMissing(state)}" : WhatWasMissing(state);
        }

        // Czego zabrakło do ucieczki i gdzie to leżało (po końcu gry mapa nie jest już tajemnicą).
        private static string WhatWasMissing(GameState state)
        {
            string chamber = Place(state, SectorLocation.MechanismChamber);
            string exit = Place(state, SectorLocation.Exit);
            if (!EscapeRules.IsExitOpen(state))
                return $"Element ucieczki czekał w Komorze{chamber}, a Wyjście było{exit}.";
            return EscapeRules.CanPlanEscape(state)
                ? $"Element był w osadzie, a Wyjście{exit} było otwarte i znane. Zabrakło czasu na drogę."
                : $"Element był już w osadzie. Wyjście czekało{exit}, ale nikt go nie znalazł.";
        }

        private static string Place(GameState state, SectorLocation location)
        {
            Sector sector = EscapeRules.Find(state.Labyrinth, location);
            return sector != null ? $" w strefie {sector.Label}" : "";
        }

        private static string PeopleCount(int count)
        {
            return count == 1 ? "1 osoba" : count <= 4 ? $"{count} osoby" : $"{count} osób";
        }

        // ---------- ludzie ----------

        private static List<EpilogueCard> People(GameState state)
        {
            bool escaped = state.Outcome == GameOutcome.Escaped;
            int? traveller = EpilogueText.TravellerId(state);
            bool grief = state.Fallen.Count > 0;
            int index = 0;
            var cards = new List<(int Id, EpilogueCard Card)>();
            foreach (Resident resident in state.Residents)
            {
                bool fulfilled = resident.Wish != null && resident.Wish.IsFulfilled;
                bool wounded = state.Chronicle.Exists(entry => entry.Kind == ChronicleKind.Wounded && entry.ResidentId == resident.Id);
                // Po stracie plecak niesie jedna osoba: pierwsza, o której nie ma nic innego do powiedzenia.
                bool grieving = grief && !fulfilled && !StatusRules.IsWounded(resident);
                if (grieving)
                    grief = false;
                bool isTraveller = resident.Id == traveller;
                cards.Add((resident.Id, new EpilogueCard
                {
                    Portrait = UiPortraits.Of(state, resident.Id),
                    Name = resident.Name,
                    Badge = fulfilled ? "pragnienie" : wounded ? "rana" : "",
                    Tone = fulfilled ? EndingTone.Good : EndingTone.Warning,
                    Text = escaped ? EpilogueText.Escaped(state, resident, grieving, isTraveller) : EpilogueText.Trapped(state, resident, isTraveller, ref index)
                }));
            }
            foreach (FallenResident fallen in state.Fallen)
                cards.Add((fallen.Id, new EpilogueCard { Portrait = UiPortraits.Of(state, fallen.Id), Name = fallen.Name, Badge = $"nie żyje, dzień {fallen.Day}", Tone = EndingTone.Danger, Text = EpilogueText.Fallen(fallen) }));
            cards.Sort((a, b) => a.Id.CompareTo(b.Id));
            return cards.ConvertAll(card => card.Card);
        }

        // ---------- liczby ----------

        private static void AddNumbers(GameState state, EndingDetails details)
        {
            int mapped = LabyrinthRules.CountInState(state.Labyrinth, SectorState.Mapped) + LabyrinthRules.CountInState(state.Labyrinth, SectorState.Explored) - 1;
            details.Numbers.Add(($"{mapped} z {state.Labyrinth.All.Count - 1}", "zmapowanych stref"));
            details.Numbers.Add((state.Expeditions.FindAll(expedition => expedition.IsFinished).Count.ToString(), "wypraw"));
            if (state.Config.HasWishes)
                details.Numbers.Add(($"{state.Chronicle.FindAll(entry => entry.Kind == ChronicleKind.WishFulfilled).Count} z {state.Residents.Count + state.Fallen.Count}", "spełnionych pragnień"));
            details.Numbers.Add((ShortageDays(state).Count.ToString(), "dni z brakami"));
        }

        private static List<int> ShortageDays(GameState state)
        {
            var days = new List<int>();
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if ((entry.Kind == ChronicleKind.FoodShortage || entry.Kind == ChronicleKind.WaterShortage) && !days.Contains(entry.Day))
                    days.Add(entry.Day);
            }
            return days;
        }

        // ---------- wnioski ----------

        // Ze wszystkich gier gracza, nie tylko z tej.
        private static List<string> Undiscovered(GameState state, DiscoveryCodex codex)
        {
            GameContent content = state.Content;
            int items = Count(content.Equipment, item => codex.IsKnown(DiscoveryKind.Item, item.Id));
            var lines = new List<string> { $"Przedmioty: gotowe {items} z {content.Equipment.Count}" };

            var hazards = new List<string>();
            foreach (ExpeditionEventDefinition definition in content.ExpeditionEvents)
            {
                if (HazardRules.IsHazard(definition) && !codex.IsKnown(DiscoveryKind.Hazard, definition.Id))
                    hazards.Add(definition.Name);
            }
            if (hazards.Count > MaxNamedHazards)
            {
                int more = hazards.Count - MaxNamedHazards;
                hazards = hazards.GetRange(0, MaxNamedHazards);
                hazards.Add($"i jeszcze {more}");
            }
            lines.Add(hazards.Count > 0 ? $"Zagrożenia: {string.Join(", ", hazards)}" : "Zagrożenia: znacie już wszystkie");
            lines.Add($"Sytuacje startowe: {Count(content.Situations, situation => codex.IsKnown(DiscoveryKind.Situation, situation.Id))} z {content.Situations.Count}"
                + $" · Dziennik: {Count(content.Pages, page => codex.IsKnown(DiscoveryKind.Page, page.Landmark.ToString()))} z {content.Pages.Count} kartek");
            return lines;
        }

        private static int Count<T>(IEnumerable<T> all, System.Func<T, bool> isKnown)
        {
            int count = 0;
            foreach (T one in all)
                count += isKnown(one) ? 1 : 0;
            return count;
        }

        private static List<string> Causes(GameState state)
        {
            var lines = new List<string>();
            List<int> shortages = ShortageDays(state);
            if (shortages.Count > 0)
                lines.Add(UiText.Colored(UiColors.WarningHex, $"Dni z brakiem żywności lub wody: {shortages.Count}, pierwszy był dzień {shortages[0]}."));
            if (ClueRules.SearchedGoals(state).Count > 0)
            {
                var unread = new List<string>();
                foreach (Sector sector in state.Labyrinth.All)
                {
                    if (sector.Landmark != Landmark.None && !sector.IsKnown)
                        unread.Add($"{ClueWords.Name(sector.Landmark)} ({sector.Label})");
                }
                if (unread.Count > 0)
                    lines.Add($"Wskazówki o drodze czekały tu: {string.Join(", ", unread)}.");
            }
            var items = new HashSet<string>();
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if (entry.Kind == ChronicleKind.ItemMade)
                    items.Add(entry.Detail);
            }
            lines.Add($"Przedmioty: gotowe {items.Count} z {state.Content.Equipment.Count} · Dziennik: {state.Pages.Count} z {state.Content.Pages.Count} kartek");
            return lines;
        }
    }
}
