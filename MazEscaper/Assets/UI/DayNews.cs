using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co się zmieniło od wczorajszego wieczoru: wydarzenia, które się zaczęły albo są zapowiedziane, zamykane przejście,
    /// nowe statusy i to, co można zrobić w Warsztacie. Zastępuje dawny Poranek, w którym gracz tylko czytał.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: DayNewsWindow.
    /// </summary>
    public static class DayNews
    {
        // Pusta lista: nie ma o czym mówić. Sam Warsztat to za mało, bo jego licznik i tak widać na przycisku.
        public static List<DetailRow> Build(GameState state)
        {
            var rows = new List<DetailRow>();
            if (state.CurrentDay <= 1 || state.Phase != Phase.Day || state.IsOver)
                return rows;
            foreach (DayCard card in UiDayCards.New(state))
                rows.Add(Event(card));
            if (state.NextClosing != null && state.NextClosing.Day > state.CurrentDay)
            {
                rows.Add(new DetailRow
                {
                    IconId = "closed", Tone = CardTone.Warning, Title = UiText.Colored(UiColors.WarningHex, "Jutro zamknie sie przejscie"),
                    Text = UiText.Capitalized(PassageWords.Name(state.Labyrinth, state.NextClosing.Passage)) + "."
                });
            }
            foreach (StatusChange change in state.RecentStatusChanges)
            {
                if (Status(state, change) is DetailRow row)
                    rows.Add(row);
            }
            if (rows.Count > 0 && WorkshopCatalog.Ready(state).Count > 0)
            {
                rows.Add(new DetailRow
                {
                    IconId = "workshop", Tone = CardTone.Good, Title = UiText.Colored(UiColors.PositiveStatusHex, $"W Warsztacie: {WorkshopCatalog.Ready(state).Count} do zrobienia"),
                    Text = UiWorkshopText.ReadyLine(state) + "."
                });
            }
            return rows;
        }

        private static DetailRow Event(DayCard card)
        {
            string text = card.Effect.Length > 0 && card.Detail.Length > 0 ? $"{card.Detail}. {card.Effect}" : card.Detail + card.Effect;
            return new DetailRow { IconId = card.IconId, Tone = card.Tone, Title = UiText.Colored(UiColors.HexOf(card.Tone), card.Title), Text = UiText.Capitalized(text) };
        }

        // Tylko statusy, które osoba dalej ma; koniec statusu był w raporcie.
        private static DetailRow Status(GameState state, StatusChange change)
        {
            Resident resident = AssignmentRules.FindResident(state, change.ResidentId);
            ResidentStatus current = resident != null ? StatusRules.Find(resident, change.Status.Id) : null;
            if (change.Kind == StatusChangeKind.Ended || current == null)
                return null;
            string days = current.DaysLeft.HasValue ? $"; {UiTooltips.DaysLeft(current.DaysLeft.Value)}" : "";
            return new DetailRow
            {
                Portrait = UiPortraits.Of(state, resident.Id),
                Title = UiText.Colored(change.Status.IsNegative ? UiColors.WarningHex : UiColors.PositiveStatusHex, $"{resident.Name}: {change.Status.Name}"),
                Text = UiText.Capitalized(UiTooltips.StatusEffects(state, change.Status) + days)
            };
        }
    }
}
