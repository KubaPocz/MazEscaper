using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: części w osadzie: ile sztuk każdego rodzaju (po id), bez limitu miejsca (GDD 4.1). Same dane.
    /// Zmieniają: ExpeditionSystem (powrót ekipy), WorkshopSystem (wytworzenie).
    /// </summary>
    public class PartStore
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        public IEnumerable<KeyValuePair<string, int>> All
        {
            get { return counts; }
        }

        public int Total
        {
            get
            {
                int total = 0;
                foreach (int count in counts.Values)
                    total += count;
                return total;
            }
        }

        public int Count(string partId)
        {
            return partId != null && counts.TryGetValue(partId, out int count) ? count : 0;
        }

        public void Add(string partId, int amount = 1)
        {
            if (string.IsNullOrEmpty(partId) || amount < 1)
                throw new ArgumentException("Dodac mozna co najmniej jedna sztuke znanej czesci.");
            counts[partId] = Count(partId) + amount;
        }

        public void Remove(string partId)
        {
            int count = Count(partId);
            if (count <= 0)
                throw new InvalidOperationException($"Brak czesci '{partId}'.");
            if (count == 1)
                counts.Remove(partId);
            else
                counts[partId] = count - 1;
        }
    }
}
