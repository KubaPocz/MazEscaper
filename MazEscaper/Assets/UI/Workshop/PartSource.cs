using Core;

namespace UI
{
    /// <summary>
    /// Rola: skąd wziąć brakującą część, od najprostszego sposobu: znany schemat, znana strefa, dalszy labirynt albo dopiero schemat.
    /// Korzysta tylko z tego, co gracz już wie. Zmienia: nic. Używane przez: WorkshopDetailsBuilder, WorkshopRows.
    /// </summary>
    public class PartSource
    {
        public string Text { get; private set; }
        // Strefa, którą można pokazać na mapie, albo null.
        public int? SectorId { get; private set; }

        public static PartSource Find(GameState state, string partId)
        {
            if (SchematicRules.Knows(state, SchematicKind.Part, partId))
                return new PartSource { Text = "Znasz schemat: zrobisz ja w Warsztacie." };
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (sector.IsKnown && sector.PartIds.Contains(partId))
                    return new PartSource { SectorId = sector.Id, Text = $"Strefa {sector.Label} na mapie: zostalo tam {Count(sector.LootRemaining)}, w tym ta." };
            }
            return new PartSource
            {
                Text = state.PartKinds.Contains(partId)
                    ? "Lezy w labiryncie, w strefie, ktorej jeszcze nie znasz."
                    : "W tej grze nie lezy nigdzie w labiryncie. Zrobisz ja tylko ze schematu ze Skrytki rzemieslnika."
            };
        }

        private static string Count(int parts)
        {
            return parts == 1 ? "1 czesc" : $"{parts} czesci";
        }
    }
}
