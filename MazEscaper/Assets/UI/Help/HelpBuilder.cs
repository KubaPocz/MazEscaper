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
                    Text = $"Od {config.StressFearMin}% osoba nie idzie na wyprawe. Obniza go dzien wolny, Ognisko i Rozmowa."
                }
            };
            foreach (StatusDefinition status in Known(state, codex))
            {
                string remedy = UiTooltips.StatusRemedy(state, status);
                rows.Add(new DetailRow
                {
                    IconText = UiText.StatusIcon(status), Title = Title(status.Name, UiSettlerText.StatusEffect(status)),
                    Text = remedy.Length > 0 ? $"{status.Description} Jak zdjac: {remedy.TrimEnd('.')}." : status.Description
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
            return count == 1 ? "1 status jeszcze nieodkryty" : count < 5 ? $"{count} statusy jeszcze nieodkryte" : $"{count} statusow jeszcze nieodkrytych";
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
                Rule("reroll", "Kosci", "Rano kazda osoba rzuca swoimi koscmi. Przeciagnij je na budynki; klikniecie polozonej kosci ja zabiera."),
                Rule("farm", "Plon", "Oczka wszystkich kosci na budynku sie sumuja. Za wysoka sume jest premia, a liczy sie tylko najwyzszy osiagniety prog."),
                Rule("rest", "Dzien wolny", $"Jedna kosc na namiotach to caly dzien wolny: {UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu."),
                Rule("workshop", "Warsztat", "Z czesci przyniesionych z labiryntu powstaja przedmioty. Praca zajmuje jednej osobie caly dzien."),
                Rule("build", "Budowa", $"Wybierz ulepszenie i poloz na placu {config.ConstructionDice} kosci, takze w roznych dniach."),
                Rule("tower", "Wyprawa", $"Planujesz ja wieczorem, ekipa rusza rano. Idzie od {config.MinCrewSize} do {config.MaxCrewSize} osob."),
                Rule("escape", "Ucieczka", $"Znajdz Komore, zabierz z niej element i dojdz cala osada do Wyjscia, zanim minie dzien {SituationRules.ClosingDays(state)}.")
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
