using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kiedy i które przejście labiryntu może się zamknąć (GDD 6.4). Pierwsze zamyka się dzień po dostarczeniu elementu
    /// ucieczki, a najpóźniej PassageClosingLatestDay, kolejne co PassageClosingInterval dni.
    /// Nigdy nie znika przejście, bez którego jakiś sektor byłby odcięty, Komora z elementem albo Wyjście poza zasięgiem wyprawy,
    /// ani takie, którym idzie dziś ekipa.
    /// Zmienia: nic (czyste funkcje). Używane przez: PassageClosingSystem, UI.
    /// </summary>
    public static class PassageClosingRules
    {
        // Dzień następnego zamknięcia, licząc od dziś.
        public static int NextDay(GameState state)
        {
            GameConfig config = state.Config;
            int day = config.PassageClosingLatestDay;
            if (state.ClosedPassages.Count > 0)
                day = state.ClosedPassages[state.ClosedPassages.Count - 1].Day + config.PassageClosingInterval;
            else if (state.EscapeElementsFound > 0)
                day = Math.Min(day, state.CurrentDay + 1);
            return Math.Max(day, state.CurrentDay + 1);
        }

        // Najpierw przejścia, które gracz widzi na mapie: zmieniają jego plany. Nieznane tylko, gdy widocznych nie wolno zamknąć.
        public static List<SectorPair> Candidates(GameState state)
        {
            List<SectorPair> allowed = LabyrinthRules.Passages(state.Labyrinth).FindAll(passage => CanClose(state, passage));
            List<SectorPair> visible = allowed.FindAll(passage => LabyrinthRules.IsPassageVisible(state.Labyrinth, passage));
            return visible.Count > 0 ? visible : allowed;
        }

        public static bool CanClose(GameState state, SectorPair passage)
        {
            Labyrinth labyrinth = state.Labyrinth;
            Dictionary<int, int> distances = LabyrinthRules.Distances(labyrinth, passage);
            if (distances.Count < labyrinth.All.Count)
                return false;
            foreach (Sector sector in labyrinth.All)
            {
                if (IsGoal(sector) && !StaysInReach(state, sector, distances[sector.Id], passage))
                    return false;
            }
            return !IsOnRoute(state, passage);
        }

        // Czy ekipa, która jest w labiryncie, idzie albo wraca tym przejściem.
        public static bool IsOnRoute(GameState state, SectorPair passage)
        {
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsFinished || !expedition.IsAwayOn(state.CurrentDay))
                    continue;
                List<int> path = LabyrinthRules.KnownPath(state.Labyrinth, expedition.Target);
                for (int i = 1; path != null && i < path.Count; i++)
                {
                    if (passage.Equals(new SectorPair(path[i - 1], path[i])))
                        return true;
                }
            }
            return false;
        }

        private static bool IsGoal(Sector sector)
        {
            return sector.Location == SectorLocation.Exit || sector.Location == SectorLocation.MechanismChamber && sector.HasEscapeElement;
        }

        // Znany cel liczymy znaną drogą: to nią pójdzie ekipa.
        private static bool StaysInReach(GameState state, Sector goal, int distance, SectorPair without)
        {
            int reach = ExpeditionRules.MaxReachDistance(state.Config, goal.IsKnown ? MissionType.Gathering : MissionType.Mapping);
            int? path = goal.IsKnown ? LabyrinthRules.KnownPathLength(state.Labyrinth, goal.Id, without) : distance;
            return path.HasValue && path.Value <= reach;
        }
    }
}
