namespace Core
{
    /// <summary>
    /// Rola: czyste reguły drogi do ucieczki (GDD 8.1): czy Wyjście jest otwarte, gdzie są lokacje,
    /// co gracz o nich wie (Komora widoczna po zmapowaniu, Wyjście po zmapowaniu albo po otwarciu).
    /// Używane przez: ExpeditionRules (misja Ucieczka), ExpeditionSystem, UI.
    /// </summary>
    public static class EscapeRules
    {
        public static bool IsExitOpen(GameState state)
        {
            return state.EscapeElementsFound >= state.Config.EscapeElementsRequired;
        }

        public static Sector Find(Labyrinth labyrinth, SectorLocation location)
        {
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.Location == location)
                    return sector;
            }
            return null;
        }

        // Czy gracz wie, że w sektorze jest lokacja (nieznana lokacja to zwykły "?" na mapie).
        public static bool IsLocationVisible(GameState state, Sector sector)
        {
            if (sector.Location == SectorLocation.None)
                return false;
            if (sector.IsKnown)
                return true;
            return sector.Location == SectorLocation.Exit && IsExitOpen(state);
        }
    }
}
