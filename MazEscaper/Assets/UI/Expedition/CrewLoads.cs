using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: kto z ekipy niesie który przedmiot. Zasady gry liczą tylko przedmioty całej ekipy, więc o tym, kto co niesie,
    /// mówi kolejność na listach wyprawy: pierwszy przedmiot niesie pierwsza osoba, drugi druga.
    /// Przedmiot, który nie zajmuje miejsca (Pasek), dokłada się do kogokolwiek, licząc od początku.
    /// Zmienia: nic (czyste funkcje). Używane przez: CrewDraft, UiExpeditionRoad.
    /// </summary>
    public static class CrewLoads
    {
        public static List<EquipmentItem> Of(IReadOnlyList<int> members, IReadOnlyList<EquipmentItem> items, int residentId)
        {
            var carried = new List<EquipmentItem>();
            int withSlot = 0;
            int extra = 0;
            foreach (EquipmentItem item in items)
            {
                int position = item.NeedsCrewSlot ? withSlot++ : extra++;
                if (members.Count > 0 && members[position % members.Count] == residentId)
                    carried.Add(item);
            }
            return carried;
        }
    }
}
