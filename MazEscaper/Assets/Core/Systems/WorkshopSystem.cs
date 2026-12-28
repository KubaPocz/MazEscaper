using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wieczorne wytwarzanie w Warsztacie (GDD 4.10): schodzą części i surowiec z przepisu, powstaje przedmiot
    /// (albo część według schematu), albo używana sztuka odzyskuje wszystkie użycia za jedną część. Zlecenie znika. Bez osoby przy pracy zlecenie czeka na następny dzień.
    /// Zmienia: GameState.Parts, Storehouse, Equipment, WorkshopOrder, CraftedItem, CraftedPartId i RepairedItemId (raport), EventLog.
    /// Używane przez: EveningPhaseSystem.
    /// </summary>
    public static class WorkshopSystem
    {
        public static void Evening(GameState state)
        {
            state.CraftedItem = null;
            state.CraftedPartId = null;
            state.RepairedItemId = null;
            Resident crafter = WorkshopRules.Crafter(state);
            WorkshopOrder order = state.WorkshopOrder;
            EquipmentDefinition definition = WorkshopRules.Item(state, order);
            PartDefinition part = WorkshopRules.MadePart(state, order);
            EquipmentItem repaired = WorkshopRules.Repaired(state, order);
            if (crafter == null || (definition == null && part == null && repaired == null))
                return;

            // Koszt trzeba znać przed skasowaniem zlecenia.
            int wood = WorkshopRules.Cost(state, order, ResourceType.Wood);
            int stone = WorkshopRules.Cost(state, order, ResourceType.Stone);
            state.Storehouse.Wood.RemoveResource(wood);
            state.Storehouse.Stone.RemoveResource(stone);
            state.WorkshopOrder = null;
            if (repaired != null)
            {
                state.Parts.Remove(order.RepairPartId);
                repaired.Repair();
                state.RepairedItemId = repaired.Id;
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Warsztat: {crafter.Name} naprawia przedmiot {repaired.Name} (zuzyto czesc: {state.Content.FindPart(order.RepairPartId).Name}).");
                return;
            }
            if (part != null)
            {
                state.Parts.Add(part.Id);
                state.CraftedPartId = part.Id;
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Warsztat: {crafter.Name} wykonuje czesc {part.Name} wedlug schematu (zuzyto {wood} drewna i {stone} kamienia).");
                return;
            }

            foreach (string id in definition.RecipePartIds)
                state.Parts.Remove(id);
            var upgrades = new List<PartDefinition>();
            foreach (string id in order.UpgradePartIds)
            {
                state.Parts.Remove(id);
                upgrades.Add(state.Content.FindPart(id));
            }
            state.CraftedItem = state.Equipment.Create(definition, upgrades, state.Content.FindPart(order.ReturnPartId));
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Warsztat: {crafter.Name} konczy przedmiot {definition.Name} (zuzyto {definition.CostAmount} {ResourceWords.Genitive(definition.CostResource)}).");
            ChronicleSystem.Add(state, ChronicleKind.ItemMade, crafter, definition.Id);
            WishSystem.ItemMade(state, crafter);
        }
    }
}
