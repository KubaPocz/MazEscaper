using System.Collections.Generic;

namespace Core
{
    /// <summary>Rola: co gracz może odkryć na przestrzeni wielu gier.</summary>
    public enum DiscoveryKind
    {
        Item,
        Hazard,
        Situation,
        Page
    }

    /// <summary>
    /// Rola: odkrycia gracza ze wszystkich gier (profil, nie zapis): zrobione przedmioty, spotkane zagrożenia, sytuacje startowe
    /// i znalezione kartki. Record dopisuje to, co przyniosła jedna gra, i można go wołać wielokrotnie.
    /// Używane przez: ekran końca gry.
    /// </summary>
    public class DiscoveryCodex
    {
        private readonly HashSet<string> known;
        private readonly IKnownIdsStore store;

        public DiscoveryCodex(IKnownIdsStore store)
        {
            this.store = store;
            known = new HashSet<string>(store.Load());
        }

        public bool IsKnown(DiscoveryKind kind, string id)
        {
            return known.Contains(Key(kind, id));
        }

        public void Record(GameState state)
        {
            int before = known.Count;
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if (entry.Kind == ChronicleKind.ItemMade)
                    known.Add(Key(DiscoveryKind.Item, entry.Detail));
            }
            foreach (Expedition expedition in state.Expeditions)
            {
                foreach (ExpeditionEventInstance instance in expedition.Events)
                {
                    if (instance.IsResolved && HazardRules.IsHazard(instance.Definition))
                        known.Add(Key(DiscoveryKind.Hazard, instance.Definition.Id));
                }
            }
            if (state.Situation != null)
                known.Add(Key(DiscoveryKind.Situation, state.Situation.Id));
            foreach (FoundPage page in state.Pages)
                known.Add(Key(DiscoveryKind.Page, page.Landmark.ToString()));
            if (known.Count > before)
                store.Save(known);
        }

        private static string Key(DiscoveryKind kind, string id)
        {
            return $"{kind}:{id}";
        }
    }
}
