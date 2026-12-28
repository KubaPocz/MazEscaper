using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: krótkie napisy na okrągłej mapie: nazwa strefy, punkt orientacyjny i surowiec; szczegóły są w podpowiedzi i w panelu planu.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: LabyrinthMapView.
    /// </summary>
    public static class UiMapText
    {
        public static string Label(GameState state, Sector sector, Expedition expedition)
        {
            if (sector.IsBase)
                return $"<size=120%><b>Osada</b></size>\n{People(ExpeditionRules.AtHome(state).Count)}";
            var lines = new List<string>();
            string possible = UiClueText.PossibleMarks(state, UiClueText.PossibleGoals(state, sector));
            if (!sector.IsKnown && possible.Length == 0 && !sector.IsScouted)
            {
                bool frontier = LabyrinthRules.IsFrontier(state.Labyrinth, sector);
                lines.Add($"<b><size=130%>{(frontier ? "?" : UiText.Colored(UiColors.MutedHex, "?"))}</size></b>");
            }
            else
            {
                lines.Add($"<b>{sector.Label}</b>");
                if (possible.Length > 0)
                    lines.Add(UiText.Colored(UiColors.ClueHex, possible));
                if (EscapeRules.IsLocationVisible(sector))
                    lines.Add($"<b>{(sector.Location == SectorLocation.Exit ? "Wyjście" : "Komora")}</b>");
                if (sector.IsKnown && sector.Landmark != Landmark.None)
                    lines.Add($"<b>{ClueWords.Name(sector.Landmark)}</b>");
                if (sector.IsKnown || sector.IsScouted)
                    lines.Add(sector.LootRemaining > 0 ? UiText.Amount(sector.LootRemaining, sector.LootResource)
                        : UiText.Colored(UiColors.MutedHex, "pusto"));
            }
            if (expedition != null && expedition.Target == sector.Id)
                lines.Add(UiText.Colored(UiColors.PrimaryHex, "<b>wyprawa</b>"));
            return string.Join("\n", lines);
        }

        // Do górnego paska: "jutro zamknie sie jedno przejscie" albo puste.
        public static string ClosingNote(GameState state)
        {
            if (state.NextClosing == null)
                return "";
            return state.NextClosing.Day > state.CurrentDay ? "jutro zamknie się jedno przejście" : "wieczorem zamknie się przejście";
        }

        private static string People(int count)
        {
            return count == 1 ? "1 osoba" : count >= 2 && count <= 4 ? $"{count} osoby" : $"{count} osób";
        }
    }
}
