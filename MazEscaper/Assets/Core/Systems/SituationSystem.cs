using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: losuje sytuację startową (GDD 4.11) i raz, na początku gry, wprowadza jej skutki w labiryncie i schematach.
    /// Reszta skutków działa przez SituationRules. Zmienia: Sector.LootRemaining, GameState.Schematics. Używane przez: GameState.
    /// </summary>
    public static class SituationSystem
    {
        public static StartingSituationDefinition Pick(GameConfig config, GameContent content, IRandom random)
        {
            return config.HasStartingSituation && content.Situations.Count > 0
                ? content.Situations[random.NextInt(0, content.Situations.Count)] : null;
        }

        // Przed rozłożeniem części po sektorach (PartSystem).
        public static void AddParts(GameState state)
        {
            if (state.Situation == null)
                return;
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!sector.IsBase && sector.LootResource == ResourceType.Parts)
                    sector.LootRemaining += state.Situation.ExtraPartsPerSector;
            }
        }

        // Po rozłożeniu części: schemat dotyczy przedmiotu, który da się w tej grze zrobić.
        public static void TeachSchematics(GameState state, IRandom random)
        {
            int count = state.Situation?.KnownItemSchematics ?? 0;
            List<Schematic> items = SchematicRules.Available(state).FindAll(schematic => schematic.Kind == SchematicKind.Item);
            while (count-- > 0 && items.Count > 0)
            {
                int index = random.NextInt(0, items.Count);
                state.Schematics.Add(items[index]);
                items.RemoveAt(index);
            }
        }
    }
}
