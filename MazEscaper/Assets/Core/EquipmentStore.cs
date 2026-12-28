using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: gotowe wyposażenie w osadzie, każda sztuka osobno (ulepszenia, użycia). Numer sztuki jest jeden na całą grę,
    /// więc przedmiot po powrocie z wyprawy to nadal ten sam przedmiot. Kolejność: od najstarszego. Same dane.
    /// Zmieniają: WorkshopSystem (nowy przedmiot), PlanExpeditionCommand i CancelExpeditionCommand (zabranie, zwrot),
    /// ExpeditionSystem (powrót).
    /// </summary>
    public class EquipmentStore
    {
        private readonly List<EquipmentItem> items = new List<EquipmentItem>();

        public IReadOnlyList<EquipmentItem> All
        {
            get { return items; }
        }

        // Numer następnej sztuki.
        public int NextId { get; internal set; } = 1;

        public EquipmentItem Create(EquipmentDefinition definition, IReadOnlyList<PartDefinition> upgrades = null, PartDefinition returnPart = null)
        {
            var item = new EquipmentItem(NextId, definition, upgrades, returnPart);
            NextId++;
            Add(item);
            return item;
        }

        public void Add(EquipmentItem item)
        {
            if (Find(item.Id) != null)
                throw new ArgumentException($"Przedmiot {item.Id} już jest w osadzie.");
            int index = items.FindIndex(other => other.Id > item.Id);
            items.Insert(index < 0 ? items.Count : index, item);
            NextId = Math.Max(NextId, item.Id + 1);
        }

        public EquipmentItem Remove(int itemId)
        {
            EquipmentItem item = Find(itemId) ?? throw new InvalidOperationException($"Brak przedmiotu {itemId}.");
            items.Remove(item);
            return item;
        }

        public EquipmentItem Find(int itemId)
        {
            return items.Find(item => item.Id == itemId);
        }

        // Ile sztuk tego przedmiotu ma osada.
        public int Count(string equipmentId)
        {
            return items.FindAll(item => item.Definition.Id == equipmentId).Count;
        }
    }
}
