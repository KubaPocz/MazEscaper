using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: daje graczowi nową wskazówkę o szukanym celu (prototyp 2.0, Etap 5): ze zmapowanego punktu orientacyjnego
    /// (mierzoną najchętniej od niego) albo ze zdarzenia Ślad (od czegokolwiek, co gracz zna).
    /// Zawsze taką, która coś zawęża; najpierw o Komorze, a gdy jej miejsce jest już pewne, o Wyjściu.
    /// Zmienia: GameState.Clues. Używane przez: ExpeditionSystem, ExpeditionEventSystem.
    /// </summary>
    public static class ClueSystem
    {
        // null: punkt orientacyjny nie mówi już nic nowego.
        public static Clue FromLandmark(GameState state, Sector landmark)
        {
            return Give(state, true, new List<GridPosition> { landmark.Position }, ClueRules.KnownReferences(state.Labyrinth));
        }

        public static Clue FromTrail(GameState state)
        {
            return Give(state, false, ClueRules.KnownReferences(state.Labyrinth));
        }

        private static Clue Give(GameState state, bool fromLandmark, params List<GridPosition>[] referencesByPriority)
        {
            foreach (Sector goal in ClueRules.SearchedGoals(state))
            {
                foreach (List<GridPosition> references in referencesByPriority)
                {
                    List<Clue> useful = ClueRules.Useful(state, goal, references, fromLandmark);
                    if (useful.Count == 0)
                        continue;
                    Clue clue = useful[state.Random.NextInt(0, useful.Count)];
                    state.Clues.Add(clue);
                    return clue;
                }
            }
            return null;
        }
    }
}
