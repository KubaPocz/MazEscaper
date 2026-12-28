using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: szkic zlecenia układany w oknie Warsztatu: co, z jakimi ulepszeniami, którą częścią naprawić, co odda Drut i kto to zrobi.
    /// Do gry trafia dopiero po kliknięciu przycisku, jako WorkshopOrder (ToOrder) i osoba (Crafter).
    /// Zmienia: tylko siebie. Co wolno, mówi WorkshopRules. Używane przez: WorkshopView, WorkshopDetailsBuilder.
    /// </summary>
    public class WorkshopDraft
    {
        private readonly List<string> upgrades = new List<string>();
        private string returnPartId;
        private string repairPartId;
        private int? chosenCrafterId;

        public WorkshopEntry Entry { get; private set; }
        public IReadOnlyList<string> Upgrades => upgrades;

        // Nowy wiersz zaczyna od zera; dzisiejsze zlecenie wraca takie, jakie wybrano.
        public void Start(GameState state, WorkshopEntry entry)
        {
            Entry = entry;
            returnPartId = null;
            repairPartId = null;
            chosenCrafterId = null;
            upgrades.Clear();
            WorkshopOrder order = state.WorkshopOrder;
            if (!entry.Equals(WorkshopCatalog.OfOrder(state, order)))
                return;
            upgrades.AddRange(order.UpgradePartIds);
            returnPartId = order.ReturnPartId;
            repairPartId = order.RepairPartId;
            chosenCrafterId = WorkshopRules.Crafter(state)?.Id;
        }

        // Zlecenie z obecnego szkicu; null dla schematu przedmiotu (sam schemat niczego nie robi).
        public WorkshopOrder ToOrder(GameState state)
        {
            switch (Entry.Kind)
            {
                case WorkshopEntryKind.Item: return WorkshopRules.CreateOrder(state.Content, Entry.Id, upgrades, returnPartId);
                case WorkshopEntryKind.Repair: return WorkshopOrder.ForRepair(Entry.ItemId, RepairPart(state));
                case WorkshopEntryKind.PartSchematic: return WorkshopOrder.ForPart(Entry.Id);
                default: return null;
            }
        }

        // ---------- ulepszenia ----------

        public WorkshopBlockReason UpgradeBlockReason(GameState state, string partId)
        {
            return WorkshopRules.UpgradeBlockReason(state, Item(state), upgrades, partId);
        }

        // Kliknięcie ulepszenia: wybrane schodzi, niewybrane wchodzi, o ile wolno.
        public WorkshopBlockReason ToggleUpgrade(GameState state, string partId)
        {
            if (upgrades.Remove(partId))
                return WorkshopBlockReason.None;
            WorkshopBlockReason reason = UpgradeBlockReason(state, partId);
            if (reason == WorkshopBlockReason.None)
                upgrades.Add(partId);
            return reason;
        }

        // Drut: druga część z przepisu zamiast tej, która wróci teraz.
        public void SwitchReturnPart(GameState state)
        {
            IReadOnlyList<string> recipe = Item(state).RecipePartIds;
            returnPartId = ToOrder(state).ReturnPartId == recipe[0] ? recipe[1] : recipe[0];
        }

        // Wieczorem części mogły odejść razem z gotowym przedmiotem: ulepszenia, na które już ich nie starcza, znikają.
        public void DropMissing(GameState state)
        {
            if (Entry.Kind != WorkshopEntryKind.Item)
                return;
            if (!WorkshopRules.HasRecipe(state, Item(state)))
                upgrades.Clear();
            upgrades.RemoveAll(id => WorkshopRules.SpareParts(state, Item(state), upgrades, id) < 0);
        }

        // ---------- naprawa ----------

        public void ChooseRepairPart(string partId)
        {
            repairPartId = partId;
        }

        // Wybrana część albo pierwsza z przepisu, którą osada ma.
        private string RepairPart(GameState state)
        {
            IReadOnlyList<string> recipe = Item(state).RecipePartIds;
            if (repairPartId != null && state.Parts.Count(repairPartId) > 0)
                return repairPartId;
            return state.Parts.Count(recipe[0]) > 0 || state.Parts.Count(recipe[1]) == 0 ? recipe[0] : recipe[1];
        }

        // ---------- osoba ----------

        public void ChooseCrafter(int residentId)
        {
            chosenCrafterId = residentId;
        }

        // Kto to zrobi: wskazana osoba, a gdy jej nie wskazano albo nie może, ta z największą liczbą miejsc na ulepszenia. Null = nikt.
        public int? Crafter(GameState state)
        {
            WorkshopOrder order = ToOrder(state);
            if (order == null || WorkshopRules.BlockReason(state, order) != WorkshopBlockReason.None)
                return null;
            if (chosenCrafterId.HasValue && WorkshopRules.CrafterBlockReason(state, order, chosenCrafterId.Value) == AssignBlockReason.None)
                return chosenCrafterId;
            Resident best = null;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (WorkshopRules.CrafterBlockReason(state, order, resident.Id) == AssignBlockReason.None
                    && (best == null || WorkshopRules.UpgradeSlots(state, resident, null) > WorkshopRules.UpgradeSlots(state, best, null)))
                    best = resident;
            }
            return best?.Id;
        }

        private EquipmentDefinition Item(GameState state)
        {
            return state.Content.FindEquipment(Entry.Id);
        }
    }
}
