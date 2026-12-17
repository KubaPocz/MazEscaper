using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: które statusy gracz widzi pierwszy raz (są na mieszkańcach, a nie ma ich w wiedzy gracza).
    /// Kolejność: mieszkańcy po kolei, statusy w kolejności nadania, bez powtórzeń.
    /// Zmienia: nic. Używane przez: UI (karta "Nowy status").
    /// </summary>
    public static class StatusDiscoveryRules
    {
        public static List<StatusDefinition> Unknown(GameState state, IStatusCodex codex)
        {
            var found = new List<StatusDefinition>();
            var seen = new HashSet<string>();
            foreach (Resident resident in state.Residents)
            {
                foreach (ResidentStatus status in resident.Statuses)
                {
                    StatusDefinition definition = status.Definition;
                    if (!codex.IsKnown(definition.Id) && seen.Add(definition.Id))
                        found.Add(definition);
                }
            }
            return found;
        }
    }
}
