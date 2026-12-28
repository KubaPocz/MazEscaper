using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: szkic zlecenia układany w oknie Warsztatu: wybrany przedmiot, dołożone części i ta, którą odda Drut.
    /// Do gry trafia dopiero jako WorkshopOrder (ToOrder) po kliknięciu przycisku.
    /// Zmienia: tylko siebie. Co wolno, mówi WorkshopRules. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopDraft
    {
        private readonly List<string> upgrades = new List<string>();
        private string returnPartId;

        public string EquipmentId { get; private set; }
        public IReadOnlyList<string> Upgrades => upgrades;

        // Nowy przedmiot zaczyna bez ulepszeń; dzisiejsze zlecenie wraca takie, jakie wybrano.
        public void Start(GameState state, string equipmentId)
        {
            EquipmentId = equipmentId;
            returnPartId = null;
            upgrades.Clear();
            WorkshopOrder order = state.WorkshopOrder;
            if (order == null || order.EquipmentId != equipmentId)
                return;
            upgrades.AddRange(order.UpgradePartIds);
            returnPartId = order.ReturnPartId;
        }

        public WorkshopOrder ToOrder(GameState state)
        {
            return WorkshopRules.CreateOrder(state.Content, EquipmentId, upgrades, returnPartId);
        }

        public WorkshopBlockReason BlockReason(GameState state, string partId)
        {
            return WorkshopRules.UpgradeBlockReason(state, Item(state), upgrades, partId);
        }

        public WorkshopBlockReason TryAdd(GameState state, string partId)
        {
            WorkshopBlockReason reason = BlockReason(state, partId);
            if (reason == WorkshopBlockReason.None)
                upgrades.Add(partId);
            return reason;
        }

        public void RemoveAt(int index)
        {
            upgrades.RemoveAt(index);
        }

        // Drut: druga część z przepisu zamiast tej, która wróci teraz.
        public void SwitchReturnPart(GameState state)
        {
            IReadOnlyList<string> recipe = Item(state).RecipePartIds;
            returnPartId = ToOrder(state).ReturnPartId == recipe[0] ? recipe[1] : recipe[0];
        }

        public int Spare(GameState state, string partId)
        {
            return WorkshopRules.SpareParts(state, Item(state), upgrades, partId);
        }

        // Miejsca do pokazania: bez kompletu części nie ma czego ulepszać. Zajęte zostają widoczne, nawet gdy miejsc ubyło.
        public int SlotCount(GameState state)
        {
            return WorkshopRules.HasRecipe(state, Item(state))
                ? System.Math.Max(WorkshopRules.UpgradeSlots(state, Item(state)), upgrades.Count)
                : 0;
        }

        // Wieczorem części mogły odejść razem z gotowym przedmiotem: ulepszenia, na które już ich nie starcza, znikają.
        public void DropMissing(GameState state)
        {
            if (!WorkshopRules.HasRecipe(state, Item(state)))
                upgrades.Clear();
            upgrades.RemoveAll(id => Spare(state, id) < 0);
        }

        private EquipmentDefinition Item(GameState state)
        {
            return state.Content.FindEquipment(EquipmentId);
        }
    }
}
