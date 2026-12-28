using System.Collections.Generic;
using System.Linq;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: szkic ekipy układanej w panelu wyprawy: kto idzie, kto co niesie i czy bierze zapas na nocleg.
    /// Jedna osoba niesie jeden przedmiot; te, które nie zajmują miejsca, można dołożyć. To stan widoku: grę zmienia dopiero wysłanie planu.
    /// Zmienia: tylko siebie. Używane przez: ExpeditionDraft.
    /// </summary>
    public class CrewDraft
    {
        private readonly List<int> members = new List<int>();
        private readonly List<(EquipmentItem item, int carrier)> loads = new List<(EquipmentItem, int)>();

        public IReadOnlyList<int> Members => members;
        public bool Reserve { get; set; }

        public bool Includes(int residentId)
        {
            return members.Contains(residentId);
        }

        public bool IsPacked(int itemId)
        {
            return loads.Exists(load => load.item.Id == itemId);
        }

        public List<EquipmentItem> ItemsOf(int residentId)
        {
            return loads.Where(load => load.carrier == residentId).Select(load => load.item).ToList();
        }

        // replaced: osoba, w której miejsce wchodzi nowa (przejmuje jej przedmioty); null: następne wolne miejsce.
        public void Put(int residentId, int? replaced, int maxSize)
        {
            if (Includes(residentId))
                return;
            int index = replaced.HasValue ? members.IndexOf(replaced.Value) : -1;
            if (index >= 0)
            {
                members[index] = residentId;
                for (int i = 0; i < loads.Count; i++)
                {
                    if (loads[i].carrier == replaced.Value)
                        loads[i] = (loads[i].item, residentId);
                }
            }
            else if (members.Count < maxSize)
            {
                members.Add(residentId);
            }
        }

        public void Remove(int residentId)
        {
            members.Remove(residentId);
            loads.RemoveAll(load => load.carrier == residentId);
        }

        // Przedmiot zajmujący miejsce zastępuje ten, który osoba już niesie.
        public void Give(EquipmentItem item, int residentId)
        {
            Take(item.Id);
            if (item.NeedsCrewSlot)
                loads.RemoveAll(load => load.carrier == residentId && load.item.NeedsCrewSlot);
            loads.Add((item, residentId));
        }

        public void Take(int itemId)
        {
            loads.RemoveAll(load => load.item.Id == itemId);
        }

        /// <summary>Pierwsza osoba z ekipy, która udźwignie przedmiot bez zostawiania innego; null, gdy nikt.</summary>
        public int? FreeCarrier(EquipmentItem item, IReadOnlyList<int> crew)
        {
            foreach (int id in crew)
            {
                if (!item.NeedsCrewSlot || !loads.Exists(load => load.carrier == id && load.item.NeedsCrewSlot))
                    return id;
            }
            return null;
        }

        /// <summary>
        /// Plan dla podanej ekipy (przy ucieczce to cała osada, a nie wybrane osoby). Osoby z przedmiotami idą pierwsze,
        /// więc po wysłaniu CrewLoads odda każdej to, co jej dano.
        /// </summary>
        public ExpeditionPlan ToPlan(MissionType mission, int target, IReadOnlyList<int> crew)
        {
            List<(EquipmentItem item, int carrier)> taken = loads.Where(load => crew.Contains(load.carrier))
                .OrderBy(load => load.item.NeedsCrewSlot ? 0 : 1).ToList();
            List<int> carriers = taken.Where(load => load.item.NeedsCrewSlot).Select(load => load.carrier).ToList();
            IEnumerable<int> ordered = carriers.Concat(crew.Where(id => !carriers.Contains(id)));
            return new ExpeditionPlan(mission, target, ordered, Reserve, taken.Select(load => load.item.Id));
        }

        // Odwołana wyprawa wraca do panelu. chooseCrew: false przy ucieczce, bo jej skład wynika z misji.
        public void Load(Expedition expedition, bool chooseCrew)
        {
            Clear();
            Reserve = expedition.ExtraSupplyDay;
            if (chooseCrew)
                members.AddRange(expedition.MemberIds);
            foreach (int id in expedition.MemberIds)
            {
                foreach (EquipmentItem item in CrewLoads.Of(expedition.MemberIds, expedition.Items, id))
                    loads.Add((item, id));
            }
        }

        // Kto umarł albo nie może iść i czego nie ma już w osadzie, wypada ze szkicu.
        public void Prune(System.Predicate<int> canGo, System.Predicate<int> hasItem)
        {
            foreach (int id in members.Where(id => !canGo(id)).ToList())
                Remove(id);
            loads.RemoveAll(load => !hasItem(load.item.Id));
        }

        public void Clear()
        {
            members.Clear();
            loads.Clear();
            Reserve = false;
        }
    }
}
