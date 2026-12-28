using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kto pokłóci się rano (prototyp 2.0, Etap 3): dwie najbardziej zestresowane osoby w osadzie,
    /// obie ze stresem co najmniej ConflictStressMin. Bez losowania, więc wieczorem da się to przewidzieć.
    /// Najwyżej jeden Konflikt naraz.
    /// Zmienia: nic. Używane przez: ConflictSystem, widoki (ostrzeżenie).
    /// </summary>
    public static class ConflictRules
    {
        public const int PairSize = 2;

        // Para, która pokłóci się rano dnia day przy obecnym stresie, albo null.
        public static IReadOnlyList<Resident> PairOn(GameState state, int day)
        {
            StatusDefinition conflict = state.Content.FindStatus(StatusIds.Conflict);
            if (conflict == null)
                return null;

            var tense = new List<Resident>();
            foreach (Resident resident in state.Residents)
            {
                ResidentStatus current = StatusRules.Find(resident, conflict.Id);
                // Status znika wieczorem ostatniego dnia, więc trwający rano oznacza trwający spór.
                if (current != null)
                    return null;
                if (resident.Stress >= state.Config.ConflictStressMin
                    && !ExpeditionRules.IsAway(state, resident.Id, day)
                    && StatusRules.CanReceive(state, resident, conflict, false))
                    tense.Add(resident);
            }
            if (tense.Count < PairSize)
                return null;
            tense.Sort((a, b) => a.Stress != b.Stress ? b.Stress.CompareTo(a.Stress) : a.Id.CompareTo(b.Id));
            return tense.GetRange(0, PairSize);
        }
    }
}
