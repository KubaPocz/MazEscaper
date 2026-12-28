using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co leży w zakładkach okna Warsztatu i w jakiej kolejności (kolejność treści gry).
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: WorkshopView.
    /// </summary>
    public static class WorkshopCatalog
    {
        // Zakładka Części: rodzaje, które osada ma.
        public static List<WorkshopEntry> Parts(GameState state)
        {
            var entries = new List<WorkshopEntry>();
            foreach (PartDefinition part in state.Content.Parts)
            {
                if (state.Parts.Count(part.Id) > 0)
                    entries.Add(new WorkshopEntry(WorkshopEntryKind.Part, part.Id));
            }
            return entries;
        }

        // Przedmioty, do których są (craftable) albo których jeszcze brakuje części z przepisu.
        public static List<WorkshopEntry> Items(GameState state, bool craftable)
        {
            var entries = new List<WorkshopEntry>();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (WorkshopRules.HasRecipe(state, item) == craftable)
                    entries.Add(new WorkshopEntry(WorkshopEntryKind.Item, item.Id));
            }
            return entries;
        }

        // Poznane schematy: najpierw części, bo według nich można coś zrobić.
        public static List<WorkshopEntry> Schematics(GameState state)
        {
            var entries = new List<WorkshopEntry>();
            foreach (PartDefinition part in state.Content.Parts)
            {
                if (SchematicRules.Knows(state, SchematicKind.Part, part.Id))
                    entries.Add(new WorkshopEntry(WorkshopEntryKind.PartSchematic, part.Id));
            }
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (SchematicRules.Knows(state, SchematicKind.Item, item.Id))
                    entries.Add(new WorkshopEntry(WorkshopEntryKind.ItemSchematic, item.Id));
            }
            return entries;
        }

        // Co pokazać po otwarciu: dzisiejsze zlecenie, a bez niego pierwszy przedmiot, który da się zrobić.
        public static WorkshopEntry Default(GameState state)
        {
            WorkshopOrder order = state.WorkshopOrder;
            if (order?.PartId != null)
                return new WorkshopEntry(WorkshopEntryKind.PartSchematic, order.PartId);
            if (order?.EquipmentId != null)
                return new WorkshopEntry(WorkshopEntryKind.Item, order.EquipmentId);
            List<WorkshopEntry> craftable = Items(state, true);
            return craftable.Count > 0 ? craftable[0] : Items(state, false)[0];
        }
    }
}
