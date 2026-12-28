using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły drogi do ucieczki (GDD 8.1): czy Wyjście jest otwarte, gdzie są lokacje,
    /// co gracz o nich wie (obie widać po zmapowaniu, a Wyjście można też wydedukować ze wskazówek) i czy cała osada może wyjść.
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
        public static bool IsLocationVisible(Sector sector)
        {
            return sector.Location != SectorLocation.None && sector.IsKnown;
        }

        // Wyjście, którego miejsce gracz zna na pewno: zmapowane albo jedyny sektor pasujący do wskazówek
        // (wskazówki nie kłamią, więc to musi być ono). null: miejsce nie jest jeszcze pewne.
        public static Sector LocatedExit(GameState state)
        {
            Sector exit = Find(state.Labyrinth, SectorLocation.Exit);
            if (exit == null || exit.IsKnown)
                return exit;
            return ClueRules.Candidates(state, SectorLocation.Exit).Count == 1 ? exit : null;
        }

        // Wyjście otwarte i jego miejsce pewne: można planować ucieczkę, mapować go nie trzeba.
        public static bool CanPlanEscape(GameState state)
        {
            return IsExitOpen(state) && LocatedExit(state) != null;
        }

        // Ekipa ucieczki: wszyscy żyjący mieszkańcy (prototyp 2.0, Etap 5).
        public static List<int> Crew(GameState state)
        {
            var ids = new List<int>();
            foreach (Resident resident in state.Residents)
                ids.Add(resident.Id);
            return ids;
        }

        // Kto dziś wieczorem nie może ruszyć (Rana, Silne zmęczenie, Strach...): osada czeka, aż wydobrzeje.
        public static List<Resident> NotReady(GameState state)
        {
            int departure = state.CurrentDay + 1;
            return state.Residents.FindAll(resident => !ExpeditionRules.CanJoin(state, resident.Id, departure, departure));
        }
    }
}
