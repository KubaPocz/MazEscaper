using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa treść Pomocy: poznane statusy (co robią i jak je zdjąć) i zasady gry z liczbami z ustawień.
    /// Zmienia: nic. Używane przez: HelpView.
    /// </summary>
    public static class HelpBuilder
    {
        public static List<DetailRow> Statuses(GameState state, IStatusCodex codex)
        {
            GameConfig config = state.Config;
            var rows = new List<DetailRow>
            {
                new DetailRow
                {
                    IconText = UiText.StressIcon, Title = Title("Stres", $"od {config.StressPipPenaltyMin}%: -{config.StressPipPenalty} oczko"),
                    Text = $"Od {config.StressFearMin}% osoba nie idzie na wyprawę. Obniża go dzień wolny, Ognisko i Rozmowa."
                }
            };
            foreach (StatusDefinition status in Known(state, codex))
            {
                string remedy = UiTooltips.StatusRemedy(state, status);
                rows.Add(new DetailRow
                {
                    IconText = UiText.StatusIcon(status), Title = Title(status.Name, UiSettlerText.StatusEffect(status)),
                    Text = remedy.Length > 0 ? $"{status.Description} Jak zdjąć: {remedy.TrimEnd('.')}." : status.Description
                });
            }
            return rows;
        }

        // "3 statusy jeszcze nieodkryte"; puste, gdy gracz zna wszystkie.
        public static string UnknownNote(GameState state, IStatusCodex codex)
        {
            int count = state.Content.Statuses.Count - Known(state, codex).Count;
            if (count == 0)
                return "";
            return count == 1 ? "1 status jeszcze nieodkryty" : count < 5 ? $"{count} statusy jeszcze nieodkryte" : $"{count} statusów jeszcze nieodkrytych";
        }

        // Stopnie jednego stanu stoją po kolei, od najlżejszego.
        private static List<StatusDefinition> Known(GameState state, IStatusCodex codex)
        {
            var known = new List<StatusDefinition>();
            foreach (StatusDefinition head in state.Content.Statuses)
            {
                if (head.FamilyId != head.Id)
                    continue;
                foreach (StatusDefinition status in state.Content.Statuses)
                {
                    if (status.FamilyId == head.Id && codex.IsKnown(status.Id))
                        known.Add(status);
                }
            }
            return known;
        }

        public static List<DetailRow> Rules(GameState state)
        {
            GameConfig config = state.Config;
            return new List<DetailRow>
            {
                Rule("reroll", "Kości", "Rano każda osoba rzuca swoimi kośćmi. Przeciągnij je na budynki; kliknięcie położonej kości ją zabiera."),
                Rule("farm", "Plon", "Oczka wszystkich kości na budynku się sumują. Za wysoką sumę jest premia, a liczy się tylko najwyższy osiągnięty próg."),
                Rule("rest", "Dzień wolny", $"Jedna kość na namiotach to cały dzień wolny: {UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu."),
                Rule("workshop", "Warsztat", "Z części przyniesionych z labiryntu powstają przedmioty. Praca zajmuje jednej osobie cały dzień."),
                Rule("build", "Budowa", $"Wybierz ulepszenie i połóż na placu {config.ConstructionDice} kości, także w różnych dniach."),
                Rule("tower", "Wyprawa", $"Planujesz ją wieczorem, ekipa rusza rano. Idzie od {config.MinCrewSize} do {config.MaxCrewSize} osób."),
                Rule("escape", "Ucieczka", $"Znajdź Komorę, zabierz z niej element i dojdź całą osadą do Wyjścia, zanim minie dzień {SituationRules.ClosingDays(state)}.")
            };
        }

        private static DetailRow Rule(string iconId, string title, string text)
        {
            return new DetailRow { IconId = iconId, Title = title, Text = text };
        }

        private static string Title(string name, string effect)
        {
            return effect.Length > 0 ? $"{name}  <size={UiStyle.BodySize}>{UiText.Colored(UiColors.SoftHex, effect)}</size>" : name;
        }
    }
}
