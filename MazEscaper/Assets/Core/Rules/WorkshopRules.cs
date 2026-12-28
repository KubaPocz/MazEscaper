using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły Warsztatu (GDD 4.10): co można zrobić z posiadanych części, które ulepszenie pasuje, ile się ich
    /// zmieści, co można wykonać według schematu, co naprawić i kto może nad tym pracować. Jedno zlecenie dziennie; robi je jedna osoba przez cały dzień.
    /// Zmienia: nic. Używane przez: AssignmentRules, ActionRules, SetWorkshopOrderCommand, WorkshopSystem, okno Warsztatu, bot.
    /// </summary>
    public static class WorkshopRules
    {
        // Zlecenie z domyślną częścią do odzyskania, gdy jest ulepszenie Drut (bez niego wybór przepada).
        public static WorkshopOrder CreateOrder(GameContent content, string equipmentId, IReadOnlyList<string> upgradePartIds = null,
            string returnPartId = null)
        {
            EquipmentDefinition item = content.FindEquipment(equipmentId);
            string returned = null;
            if (item != null && ReturnsPart(content, upgradePartIds))
                returned = returnPartId != null && item.NeedsPart(returnPartId) ? returnPartId : item.RecipePartIds[0];
            return new WorkshopOrder(equipmentId, upgradePartIds, returned);
        }

        public static EquipmentDefinition Item(GameState state, WorkshopOrder order)
        {
            return order?.EquipmentId != null ? state.Content.FindEquipment(order.EquipmentId) : null;
        }

        // Część robiona według schematu albo null, gdy zlecenie dotyczy przedmiotu.
        public static PartDefinition MadePart(GameState state, WorkshopOrder order)
        {
            return order?.PartId != null ? state.Content.FindPart(order.PartId) : null;
        }

        // Sztuka do naprawy, która leży w osadzie, albo null.
        public static EquipmentItem Repaired(GameState state, WorkshopOrder order)
        {
            return order?.RepairItemId != null ? state.Equipment.Find(order.RepairItemId.Value) : null;
        }

        // Ile tego surowca kosztuje zlecenie (naprawa kosztuje tylko część): przedmiot z przepisu, część zawsze tyle samo drewna i kamienia.
        public static int Cost(GameState state, WorkshopOrder order, ResourceType resource)
        {
            EquipmentDefinition item = Item(state, order);
            if (item != null)
                return item.CostResource == resource ? item.CostAmount : 0;
            if (MadePart(state, order) == null)
                return 0;
            return resource == ResourceType.Wood ? state.Config.SchematicPartWood
                : resource == ResourceType.Stone ? state.Config.SchematicPartStone : 0;
        }

        // Czy osada ma obie części z przepisu.
        public static bool HasRecipe(GameState state, EquipmentDefinition item)
        {
            return MissingParts(state, item).Count == 0;
        }

        public static List<string> MissingParts(GameState state, EquipmentDefinition item)
        {
            var missing = new List<string>();
            foreach (string id in item.RecipePartIds)
            {
                if (state.Parts.Count(id) == 0)
                    missing.Add(id);
            }
            return missing;
        }

        public static bool CanMakeAnything(GameState state)
        {
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (HasRecipe(state, item))
                    return true;
            }
            return false;
        }

        // Ile sztuk części zostanie po odjęciu przepisu (gdy jest komplet) i ulepszeń.
        public static int SpareParts(GameState state, EquipmentDefinition item, IReadOnlyList<string> upgradePartIds, string partId)
        {
            int spare = state.Parts.Count(partId);
            if (item.NeedsPart(partId) && HasRecipe(state, item))
                spare--;
            foreach (string id in upgradePartIds)
            {
                if (id == partId)
                    spare--;
            }
            return spare;
        }

        public static Resident Crafter(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                if (ActivityRules.IsCraftDay(state, resident.Id))
                    return resident;
            }
            return null;
        }

        // Kość, którą rzemieślnik położył dziś w Warsztacie, albo null.
        public static Assignment CrafterDie(GameState state)
        {
            string workshopId = Action(state.Content)?.Id;
            foreach (Assignment entry in state.Assignments.Entries)
            {
                if (entry.TargetId == workshopId)
                    return entry;
            }
            return null;
        }

        // Miejsca na ulepszenia w tym przedmiocie, gdy pracuje ta osoba (Majsterkowicz i znany schemat dają po jednym więcej).
        public static int UpgradeSlots(GameState state, Resident resident, EquipmentDefinition item)
        {
            int slots = BaseSlots(state, item);
            foreach (TraitDefinition trait in resident.Traits)
                slots += trait.WorkshopUpgradeSlots;
            return slots;
        }

        // Miejsca w oknie Warsztatu: tyle, ile zmieści najlepsza osoba w osadzie (kto to robi, wybiera się w tym samym oknie).
        public static int UpgradeSlots(GameState state, EquipmentDefinition item)
        {
            int slots = BaseSlots(state, item);
            foreach (Resident resident in ExpeditionRules.AtHome(state))
                slots = System.Math.Max(slots, UpgradeSlots(state, resident, item));
            return slots;
        }

        private static int BaseSlots(GameState state, EquipmentDefinition item)
        {
            bool known = item != null && SchematicRules.Knows(state, SchematicKind.Item, item.Id);
            return state.Config.WorkshopUpgradeSlots + (known ? state.Config.SchematicUpgradeSlots : 0);
        }

        public static WorkshopBlockReason BlockReason(GameState state, WorkshopOrder order)
        {
            if (state.Phase != Phase.Day)
                return WorkshopBlockReason.NotDayPhase;
            if (order.PartId != null)
                return PartBlockReason(state, order);
            if (order.RepairItemId != null)
                return RepairBlockReason(state, order);
            EquipmentDefinition item = Item(state, order);
            if (item == null)
                return WorkshopBlockReason.UnknownItem;
            if (!HasRecipe(state, item))
                return WorkshopBlockReason.PartMissing;
            var chosen = new List<string>();
            foreach (string id in order.UpgradePartIds)
            {
                WorkshopBlockReason upgrade = UpgradeBlockReason(state, item, chosen, id);
                if (upgrade != WorkshopBlockReason.None)
                    return upgrade;
                chosen.Add(id);
            }
            bool returns = ReturnsPart(state.Content, order.UpgradePartIds);
            if (returns ? !item.NeedsPart(order.ReturnPartId) : order.ReturnPartId != null)
                return WorkshopBlockReason.WrongReturnPart;
            return HasMaterial(state, order) ? WorkshopBlockReason.None : WorkshopBlockReason.NotEnoughMaterial;
        }

        // Część robi się tylko według znanego schematu; nic do niej nie dokłada się ani nie odzyskuje.
        private static WorkshopBlockReason PartBlockReason(GameState state, WorkshopOrder order)
        {
            if (MadePart(state, order) == null)
                return WorkshopBlockReason.UnknownItem;
            if (!SchematicRules.Knows(state, SchematicKind.Part, order.PartId))
                return WorkshopBlockReason.NoSchematic;
            return HasMaterial(state, order) ? WorkshopBlockReason.None : WorkshopBlockReason.NotEnoughMaterial;
        }

        // Naprawia się tylko używaną sztukę, zanim straci ostatnie użycie, dowolną z dwóch części z jej przepisu.
        private static WorkshopBlockReason RepairBlockReason(GameState state, WorkshopOrder order)
        {
            EquipmentItem item = Repaired(state, order);
            if (item == null)
                return WorkshopBlockReason.UnknownItem;
            if (!item.IsUsed)
                return WorkshopBlockReason.RepairNotNeeded;
            if (!item.Definition.NeedsPart(order.RepairPartId))
                return WorkshopBlockReason.WrongRepairPart;
            return state.Parts.Count(order.RepairPartId) > 0 ? WorkshopBlockReason.None : WorkshopBlockReason.PartMissing;
        }

        // Dlaczego ta osoba nie zrobi dziś tego zlecenia (None = zrobi). Sprawdza na planie bez dotychczasowego wyboru
        // Warsztatu i zostawia plan taki, jaki był.
        public static AssignBlockReason CrafterBlockReason(GameState state, WorkshopOrder order, int residentId)
        {
            ActionDefinition workshop = Action(state.Content);
            if (workshop == null)
                return AssignBlockReason.UnknownTarget;
            WorkshopOrder previousOrder = state.WorkshopOrder;
            Assignment previousDie = CrafterDie(state);
            if (previousDie != null)
                state.Assignments.Remove(previousDie.ResidentId, previousDie.DieIndex);
            state.WorkshopOrder = order;
            try
            {
                return AssignmentRules.BlockReasonAny(state, residentId, workshop.Id);
            }
            finally
            {
                state.WorkshopOrder = previousOrder;
                if (previousDie != null)
                    state.Assignments.Add(previousDie.ResidentId, previousDie.DieIndex, workshop.Id);
            }
        }

        // Czynność Warsztat w treści gry albo null.
        public static ActionDefinition Action(GameContent content)
        {
            foreach (ActionDefinition action in content.Actions)
            {
                if (action.Kind == ActionKind.Workshop)
                    return action;
            }
            return null;
        }

        // Czy do przedmiotu z wybranymi już ulepszeniami można dołożyć jeszcze tę część.
        public static WorkshopBlockReason UpgradeBlockReason(GameState state, EquipmentDefinition item, IReadOnlyList<string> chosen, string partId)
        {
            if (!HasRecipe(state, item))
                return WorkshopBlockReason.PartMissing;
            if (state.Content.FindPart(partId) == null || !item.AcceptsUpgrade(partId))
                return WorkshopBlockReason.UpgradeDoesNotFit;
            foreach (string id in chosen)
            {
                if (id == partId)
                    return WorkshopBlockReason.UpgradeRepeated;
            }
            if (SpareParts(state, item, chosen, partId) < 1)
                return WorkshopBlockReason.NoSparePart;
            return chosen.Count >= UpgradeSlots(state, item) ? WorkshopBlockReason.NoFreeSlot : WorkshopBlockReason.None;
        }

        // Surowce na zlecenie obok kosztów innych dzisiejszych czynności (Ognisko).
        public static bool HasMaterial(GameState state, WorkshopOrder order)
        {
            return HasMaterial(state, order, ResourceType.Wood) && HasMaterial(state, order, ResourceType.Stone);
        }

        private static bool HasMaterial(GameState state, WorkshopOrder order, ResourceType resource)
        {
            int cost = Cost(state, order, resource);
            return cost == 0 || ActionRules.CostToday(state, resource, withWorkshop: false) + cost
                <= state.Storehouse.Get(resource).CurrentAmount;
        }

        private static bool ReturnsPart(GameContent content, IReadOnlyList<string> upgradePartIds)
        {
            foreach (string id in upgradePartIds ?? new string[0])
            {
                PartDefinition part = content.FindPart(id);
                if (part != null && part.ReturnsRecipePart)
                    return true;
            }
            return false;
        }
    }
}
