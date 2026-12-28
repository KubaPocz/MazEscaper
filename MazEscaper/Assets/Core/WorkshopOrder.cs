using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: co gracz wybrał do zrobienia w Warsztacie: przedmiot, dołożone części i część, którą odda Drut,
    /// albo sama część według schematu (ForPart),
    /// albo naprawa gotowej sztuki jedną częścią z jej przepisu (ForRepair). Tylko dane.
    /// Tworzy: WorkshopRules.CreateOrder, ForPart, ForRepair. Ocenia: WorkshopRules.BlockReason. Wykonuje wieczorem: WorkshopSystem.
    /// </summary>
    public class WorkshopOrder
    {
        public string EquipmentId { get; }
        public IReadOnlyList<string> UpgradePartIds { get; }
        public string ReturnPartId { get; }
        // Część robiona według schematu; wtedy EquipmentId jest puste.
        public string PartId { get; private set; }
        // Naprawa: numer sztuki i część, która na nią pójdzie; wtedy EquipmentId i PartId są puste.
        public int? RepairItemId { get; private set; }
        public string RepairPartId { get; private set; }

        public WorkshopOrder(string equipmentId, IEnumerable<string> upgradePartIds = null, string returnPartId = null)
        {
            EquipmentId = equipmentId;
            UpgradePartIds = new List<string>(upgradePartIds ?? new string[0]);
            ReturnPartId = returnPartId;
        }

        public static WorkshopOrder ForPart(string partId)
        {
            return new WorkshopOrder(null) { PartId = partId };
        }

        public static WorkshopOrder ForRepair(int itemId, string partId)
        {
            return new WorkshopOrder(null) { RepairItemId = itemId, RepairPartId = partId };
        }

        // Ten sam przedmiot z tymi samymi ulepszeniami (w dowolnej kolejności) i częścią do odzyskania.
        public bool SameAs(WorkshopOrder other)
        {
            return other != null && EquipmentId == other.EquipmentId && PartId == other.PartId && ReturnPartId == other.ReturnPartId
                && RepairItemId == other.RepairItemId && RepairPartId == other.RepairPartId
                && new HashSet<string>(UpgradePartIds).SetEquals(other.UpgradePartIds);
        }
    }
}
