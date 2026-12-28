using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co leży na liście każdej zakładki okna Warsztatu i w jakiej kolejności (kolejność treści gry).
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: WorkshopView, WorkshopDraft.
    /// </summary>
    public static class WorkshopCatalog
    {
        // Tyle przedmiotów z jedną brakującą częścią widać od razu; resztę odsłania przycisk.
        public const int MissingShown = 3;

        // Przedmioty, którym brakuje dokładnie tylu części z przepisu (0 = można robić).
        public static List<WorkshopEntry> Items(GameState state, int missingParts)
        {
            var entries = new List<WorkshopEntry>();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (WorkshopRules.MissingParts(state, item).Count == missingParts)
                    entries.Add(new WorkshopEntry(WorkshopEntryKind.Item, item.Id));
            }
            return entries;
        }

        // Co można dziś zlecić: są części i materiał, a Warsztat nie ma jeszcze pracy.
        public static List<WorkshopEntry> Ready(GameState state)
        {
            if (state.WorkshopOrder != null || state.IsOver)
                return new List<WorkshopEntry>();
            return Items(state, 0).FindAll(entry => WorkshopRules.HasMaterial(state, WorkshopRules.CreateOrder(state.Content, entry.Id)));
        }

        // Gotowe sztuki w osadzie: najpierw używane, bo tylko te można naprawić.
        public static List<WorkshopEntry> Owned(GameState state)
        {
            var used = new List<WorkshopEntry>();
            var fresh = new List<WorkshopEntry>();
            foreach (EquipmentItem item in state.Equipment.All)
                (item.IsUsed ? used : fresh).Add(new WorkshopEntry(WorkshopEntryKind.Repair, item.Definition.Id, item.Id));
            used.AddRange(fresh);
            return used;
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

        // Pierwszy wiersz zakładki albo null, gdy jest pusta.
        public static WorkshopEntry? First(GameState state, WorkshopTab tab)
        {
            List<WorkshopEntry> entries = tab == WorkshopTab.Repair ? Owned(state) : tab == WorkshopTab.Schematics ? Schematics(state) : Items(state, 0);
            if (tab == WorkshopTab.Make && entries.Count == 0)
                entries = Items(state, 1);
            if (tab == WorkshopTab.Make && entries.Count == 0)
                entries = Items(state, EquipmentDefinition.RecipeParts);
            return entries.Count > 0 ? entries[0] : (WorkshopEntry?)null;
        }

        // Co pokazać po otwarciu: dzisiejsze zlecenie, a bez niego pierwszy przedmiot.
        public static WorkshopEntry Default(GameState state)
        {
            return OfOrder(state, state.WorkshopOrder) ?? First(state, WorkshopTab.Make).Value;
        }

        // Wiersz, którego dotyczy zlecenie; null bez zlecenia albo gdy naprawianej sztuki nie ma już w osadzie.
        public static WorkshopEntry? OfOrder(GameState state, WorkshopOrder order)
        {
            if (order?.PartId != null)
                return new WorkshopEntry(WorkshopEntryKind.PartSchematic, order.PartId);
            if (order?.EquipmentId != null)
                return new WorkshopEntry(WorkshopEntryKind.Item, order.EquipmentId);
            EquipmentItem repaired = WorkshopRules.Repaired(state, order);
            return repaired != null ? new WorkshopEntry(WorkshopEntryKind.Repair, repaired.Definition.Id, repaired.Id) : (WorkshopEntry?)null;
        }

        // Czy ten wiersz jeszcze istnieje (sztuka mogła pójść na wyprawę).
        public static bool Exists(GameState state, WorkshopEntry entry)
        {
            return entry.Kind != WorkshopEntryKind.Repair || state.Equipment.Find(entry.ItemId) != null;
        }
    }
}
