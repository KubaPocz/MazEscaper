using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zbiór poznanych statusów; każde nowe id od razu zapisuje w store, więc wiedza przetrwa zamknięcie gry.
    /// </summary>
    public class StatusCodex : IStatusCodex
    {
        private readonly HashSet<string> known;
        private readonly IStatusCodexStore store;

        public StatusCodex(IStatusCodexStore store)
        {
            this.store = store;
            known = new HashSet<string>(store.Load());
        }

        public bool IsKnown(string statusId)
        {
            return known.Contains(statusId);
        }

        public void MarkKnown(string statusId)
        {
            if (known.Add(statusId))
                store.Save(known);
        }
    }

    /// <summary>Rola: store bez trwałości (testy, symulacje).</summary>
    public class InMemoryStatusCodexStore : IStatusCodexStore
    {
        private readonly List<string> ids = new List<string>();

        public IEnumerable<string> Load()
        {
            return ids.ToArray();
        }

        public void Save(IEnumerable<string> statusIds)
        {
            ids.Clear();
            ids.AddRange(statusIds);
        }
    }
}
