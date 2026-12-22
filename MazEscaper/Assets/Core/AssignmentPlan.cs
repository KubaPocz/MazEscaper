using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: plan dnia: która kość którego mieszkańca idzie do którego celu (prototyp 2.0, Etap 2).
    /// Same dane. Reguły (co wolno przydzielić) są w AssignmentRules, wartości kości w SettlementDice.
    /// Plan jest czyszczony na początku każdego dnia (wejście w Poranek).
    /// </summary>
    public class AssignmentPlan
    {
        public const string RestId = "rest";

        private readonly List<Assignment> entries = new List<Assignment>();

        public IReadOnlyList<Assignment> Entries
        {
            get { return entries; }
        }

        // Cel kości albo null, gdy kość jest wolna.
        public string TargetOf(int residentId, int dieIndex)
        {
            Assignment entry = Find(residentId, dieIndex);
            return entry == null ? null : entry.TargetId;
        }

        public bool IsAssigned(int residentId, int dieIndex)
        {
            return Find(residentId, dieIndex) != null;
        }

        // Ile kości mieszkańca jest na tym celu.
        public int DiceCount(int residentId, string targetId)
        {
            return DiceIndexes(residentId, targetId).Count;
        }

        // Indeksy kości mieszkańca na tym celu, rosnąco.
        public List<int> DiceIndexes(int residentId, string targetId)
        {
            var indexes = new List<int>();
            foreach (Assignment entry in entries)
            {
                if (entry.ResidentId == residentId && entry.TargetId == targetId)
                    indexes.Add(entry.DieIndex);
            }
            indexes.Sort();
            return indexes;
        }

        public int DiceUsedBy(int residentId)
        {
            int total = 0;
            foreach (Assignment entry in entries)
            {
                if (entry.ResidentId == residentId)
                    total++;
            }
            return total;
        }

        public int DiceOn(string targetId)
        {
            int total = 0;
            foreach (Assignment entry in entries)
            {
                if (entry.TargetId == targetId)
                    total++;
            }
            return total;
        }

        public void Add(int residentId, int dieIndex, string targetId)
        {
            if (IsAssigned(residentId, dieIndex))
                throw new InvalidOperationException("Ta kosc jest juz przydzielona.");
            entries.Add(new Assignment(residentId, dieIndex, targetId));
        }

        public void Remove(int residentId, int dieIndex)
        {
            Assignment entry = Find(residentId, dieIndex);
            if (entry == null)
                throw new InvalidOperationException("Ta kosc nie jest przydzielona.");
            entries.Remove(entry);
        }

        public void Clear()
        {
            entries.Clear();
        }

        // Zastępuje zawartość kopią innego planu (np. zapamiętanie wczorajszego dnia dla Wprawy).
        public void CopyFrom(AssignmentPlan other)
        {
            entries.Clear();
            foreach (Assignment entry in other.entries)
                entries.Add(new Assignment(entry.ResidentId, entry.DieIndex, entry.TargetId));
        }

        private Assignment Find(int residentId, int dieIndex)
        {
            foreach (Assignment entry in entries)
            {
                if (entry.ResidentId == residentId && entry.DieIndex == dieIndex)
                    return entry;
            }
            return null;
        }
    }
}
