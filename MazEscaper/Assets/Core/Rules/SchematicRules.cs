using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły schematów (GDD 4.10): które osada zna, które może jeszcze znaleźć i jak je nazwać w tekście.
    /// Schemat przedmiotu trafia się tylko do tego, co da się w tej grze zrobić; schemat części do każdej, także takiej,
    /// której w labiryncie nie ma.
    /// Zmienia: nic. Używane przez: SchematicSystem, WorkshopRules, ExpeditionEventSystem, UI.
    /// </summary>
    public static class SchematicRules
    {
        // Tyle schematów leży w skrytce; ekipa zabiera jeden.
        public const int OffersPerStash = 2;
        public const string Placeholder = "{schematic}";

        public static bool Knows(GameState state, SchematicKind kind, string id)
        {
            return state.Schematics.Exists(known => known.Kind == kind && known.Id == id);
        }

        public static List<Schematic> Available(GameState state)
        {
            var available = new List<Schematic>();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (CanGetPart(state, item.RecipePartIds[0]) && CanGetPart(state, item.RecipePartIds[1]))
                    available.Add(new Schematic(SchematicKind.Item, item.Id));
            }
            foreach (PartDefinition part in state.Content.Parts)
                available.Add(new Schematic(SchematicKind.Part, part.Id));
            available.RemoveAll(schematic => state.Schematics.Contains(schematic) || IsCarried(state, schematic));
            return available;
        }

        // Skrytka ma sens tylko wtedy, gdy jest z czego wybierać.
        public static bool CanFindStash(GameState state)
        {
            return Available(state).Count >= OffersPerStash;
        }

        public static bool OffersSchematics(ExpeditionEventDefinition definition)
        {
            foreach (ExpeditionOptionDefinition option in definition.Options)
            {
                if (option.Effect.SchematicOffer > 0)
                    return true;
            }
            return false;
        }

        public static string Name(GameContent content, Schematic schematic)
        {
            return schematic.Kind == SchematicKind.Item ? content.FindEquipment(schematic.Id).Name : content.FindPart(schematic.Id).Name;
        }

        // Wstawia nazwę w miejsce {schematic} (nazwa opcji, dziennik).
        public static string Fill(GameContent content, string text, Schematic schematic)
        {
            return schematic != null ? text.Replace(Placeholder, Name(content, schematic)) : text;
        }

        private static bool CanGetPart(GameState state, string partId)
        {
            return state.PartKinds.Contains(partId) || Knows(state, SchematicKind.Part, partId);
        }

        private static bool IsCarried(GameState state, Schematic schematic)
        {
            return state.Expeditions.Exists(expedition => !expedition.IsFinished && expedition.SchematicFinds.Contains(schematic));
        }
    }
}
