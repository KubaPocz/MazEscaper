using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: jedna reguła wyglądu strefy dla mapy 2D i makiety 3D, żeby obie zawsze mówiły to samo.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: LabyrinthMapView, UiZonePins, World.LabyrinthModelView.
    /// </summary>
    public static class ZoneLooks
    {
        // focus: cel, którego strefy podświetlamy; null = oba.
        public static ZoneLook Of(GameState state, Sector sector, SectorLocation? focus = null)
        {
            if (sector.IsBase)
                return ZoneLook.Settlement;
            if (EscapeRules.IsLocationVisible(sector))
                return ZoneLook.Found;
            if (sector.IsKnown)
                return ZoneLook.Known;
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            return (focus.HasValue ? possible.Contains(focus.Value) : possible.Count > 0) ? ZoneLook.Fitting : ZoneLook.Unknown;
        }
    }
}
