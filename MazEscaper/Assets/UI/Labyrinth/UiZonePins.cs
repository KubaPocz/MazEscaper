using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa tabliczki stref nad makietą labiryntu. Mówi tylko to, co gracz wie (tak samo jak mapa 2D).
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: World.LabyrinthPinsView.
    /// </summary>
    public static class UiZonePins
    {
        public static ZonePin Of(GameState state, Sector sector, SectorLocation focus, int? target)
        {
            var pin = new ZonePin
            {
                SectorId = sector.Id,
                Name = Name(state, sector),
                Selected = sector.Id == target,
                Tooltip = UiExpeditionText.SectorTooltip(state, sector)
            };
            if (sector.IsBase)
                return pin;
            ZoneLook look = ZoneLooks.Of(state, sector, focus);
            pin.Clue = look == ZoneLook.Found || look == ZoneLook.Fitting;
            if (look == ZoneLook.Found)
                pin.Mark = pin.FullMark = $"<b>{(sector.Location == SectorLocation.Exit ? "Wyjscie" : "Komora")}</b>";
            else if (look == ZoneLook.Fitting)
                pin.Mark = IsCertain(state, focus) ? UiClueText.PossibleMarks(state, new[] { focus }) : "<b>?</b>";
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (possible.Count > 0)
                pin.FullMark = UiClueText.PossibleMarks(state, possible).Replace("\n", " ");
            if ((sector.IsKnown || sector.IsScouted) && sector.LootRemaining > 0)
            {
                pin.Loot = sector.LootResource;
                pin.Amount = $"<b>{sector.LootRemaining}</b>";
            }
            return pin;
        }

        /// <summary>Kiedy zamknie się zapowiedziane przejście: "jutro" albo "wieczorem".</summary>
        public static string ClosingTime(GameState state)
        {
            return state.NextClosing.Day > state.CurrentDay ? "jutro" : "wieczorem";
        }

        private static bool IsCertain(GameState state, SectorLocation goal)
        {
            return ClueRules.Candidates(state, goal).Count == 1;
        }

        // Szara nazwa: strefa jeszcze poza zasięgiem, bo żadne znane przejście do niej nie prowadzi.
        private static string Name(GameState state, Sector sector)
        {
            if (sector.IsBase)
                return "<b>Osada</b>";
            if (!sector.IsKnown && !LabyrinthRules.IsFrontier(state.Labyrinth, sector))
                return UiText.Colored(UiColors.MutedHex, sector.Label);
            return sector.IsKnown && sector.Landmark != Landmark.None
                ? $"<b>{sector.Label}</b> {ClueWords.Name(sector.Landmark)}" : $"<b>{sector.Label}</b>";
        }
    }
}
