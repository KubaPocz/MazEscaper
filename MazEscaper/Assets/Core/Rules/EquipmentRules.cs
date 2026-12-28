using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wyposażenia na wyprawie (GDD 3.4, 4.10): premie zabranych przedmiotów, ile się zmieści,
    /// czym ekipa rozwiąże zdarzenie i co zadziała samo (Ochraniacze, Hamak).
    /// Zmienia: nic. Używane przez: ExpeditionRules, ExpeditionSystem, ExpeditionEventSystem, widoki, boty.
    /// </summary>
    public static class EquipmentRules
    {
        public static int ExtraTime(IEnumerable<EquipmentItem> items)
        {
            return Sum(items, item => item.ExtraTime);
        }

        public static int LootPercent(IEnumerable<EquipmentItem> items)
        {
            return Sum(items, item => item.Definition.LootPercent);
        }

        public static int StressReliefPerDay(IEnumerable<EquipmentItem> items)
        {
            return Sum(items, item => item.StressReliefPerDay);
        }

        // Ile miejsc w ekipie zajmują przedmioty: po jednym, z Paskiem żadnego.
        public static int CrewSlots(IEnumerable<EquipmentItem> items)
        {
            return Sum(items, item => item.NeedsCrewSlot ? 1 : 0);
        }

        public static bool RevealsSurprises(IEnumerable<EquipmentItem> items)
        {
            return First(items, item => item.RevealsSurprises) != null;
        }

        public static bool ScoutsNeighbours(IEnumerable<EquipmentItem> items)
        {
            return First(items, item => item.Definition.ScoutsNeighbours) != null;
        }

        // Przedmiot, który zatrzyma następną ranę, albo null.
        public static EquipmentItem WoundShield(IEnumerable<EquipmentItem> items)
        {
            return First(items, item => item.Definition.StopsWound && !item.IsWornOut);
        }

        // Przedmiot, dzięki któremu nocleg nie męczy, albo null.
        public static EquipmentItem NightRest(IEnumerable<EquipmentItem> items)
        {
            return First(items, item => item.Definition.NightRest && !item.IsWornOut);
        }

        // Sztuki z magazynu osady dla numerów z planu; nieznane numery pominięte (zgłasza je BlockReason).
        public static List<EquipmentItem> Items(GameState state, IEnumerable<int> itemIds)
        {
            var items = new List<EquipmentItem>();
            foreach (int id in itemIds)
            {
                EquipmentItem item = state.Equipment.Find(id);
                if (item != null)
                    items.Add(item);
            }
            return items;
        }

        // Tylko to, co osada ma, po jednej sztuce każdego rodzaju i nie więcej niż osób w ekipie.
        public static ExpeditionBlockReason BlockReason(GameState state, IReadOnlyList<int> itemIds, int crewSize)
        {
            List<EquipmentItem> items = Items(state, itemIds);
            if (items.Count != itemIds.Count)
                return ExpeditionBlockReason.EquipmentMissing;
            var kinds = new HashSet<string>();
            foreach (EquipmentItem item in items)
            {
                if (!kinds.Add(item.Definition.Id))
                    return ExpeditionBlockReason.EquipmentRepeated;
            }
            return CrewSlots(items) > crewSize ? ExpeditionBlockReason.TooMuchEquipment : ExpeditionBlockReason.None;
        }

        // Czym ekipa zapłaci za opcję z przedmiotem (null = nie ma czym). Najpierw to, co nic nie kosztuje:
        // ulepszenie (raz na wyprawę), przedmiot, który i tak zużyje się w drodze (Latarka, też raz), potem zwykłe użycie.
        public static EquipmentSolution Solver(Expedition expedition, ExpeditionOptionDefinition option)
        {
            foreach (EquipmentItem item in expedition.Items)
            {
                if (item.HasUpgrade(option.UpgradePartId) && !expedition.HasSolved(item.Id, true))
                    return new EquipmentSolution(item, true);
            }
            EquipmentItem best = null;
            foreach (EquipmentItem item in expedition.Items)
            {
                if (!option.AcceptsEquipment(item.Definition.Id) || item.IsWornOut)
                    continue;
                if (item.Definition.WorksWholeExpedition && !expedition.HasSolved(item.Id, false))
                    return new EquipmentSolution(item, false);
                if (!item.Definition.WorksWholeExpedition && best == null)
                    best = item;
            }
            return best != null ? new EquipmentSolution(best, false) : null;
        }

        private static int Sum(IEnumerable<EquipmentItem> items, Func<EquipmentItem, int> value)
        {
            int total = 0;
            foreach (EquipmentItem item in items)
                total += value(item);
            return total;
        }

        private static EquipmentItem First(IEnumerable<EquipmentItem> items, Predicate<EquipmentItem> matches)
        {
            foreach (EquipmentItem item in items)
            {
                if (matches(item))
                    return item;
            }
            return null;
        }
    }
}
