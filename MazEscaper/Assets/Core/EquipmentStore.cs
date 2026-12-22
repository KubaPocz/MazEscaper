using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: gotowe wyposażenie w osadzie: ile sztuk każdego przedmiotu (po id). Same dane.
    /// Zmieniają: WorkshopSystem (nowy przedmiot), PlanExpeditionCommand i CancelExpeditionCommand (zabranie, zwrot).
    /// </summary>
    public class EquipmentStore
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        public IEnumerable<KeyValuePair<string, int>> All
        {
            get { return counts; }
        }

        public int Count(string equipmentId)
        {
            return equipmentId != null && counts.TryGetValue(equipmentId, out int count) ? count : 0;
        }

        public void Add(string equipmentId, int amount = 1)
        {
            if (string.IsNullOrEmpty(equipmentId) || amount < 1)
                throw new ArgumentException("Dodac mozna co najmniej jedna sztuke znanego przedmiotu.");
            counts[equipmentId] = Count(equipmentId) + amount;
        }

        public void Remove(string equipmentId)
        {
            int count = Count(equipmentId);
            if (count <= 0)
                throw new InvalidOperationException($"Brak przedmiotu '{equipmentId}'.");
            if (count == 1)
                counts.Remove(equipmentId);
            else
                counts[equipmentId] = count - 1;
        }
    }
}
