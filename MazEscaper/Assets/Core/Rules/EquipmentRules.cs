using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły wyposażenia i warsztatu (prototyp 2.0, Etap 4): premie zabranych przedmiotów,
    /// czy osada je ma i który przedmiot robi dziś warsztat.
    /// Zmienia: nic. Używane przez: ExpeditionRules, ExpeditionDiceSystem, WorkshopSystem, komendy, widoki, boty.
    /// </summary>
    public static class EquipmentRules
    {
        public static int ExtraTime(GameContent content, IEnumerable<string> equipmentIds)
        {
            int total = 0;
            foreach (EquipmentDefinition item in Find(content, equipmentIds))
                total += item.ExtraTime;
            return total;
        }

        public static int ExtraDice(GameContent content, IEnumerable<string> equipmentIds)
        {
            int total = 0;
            foreach (EquipmentDefinition item in Find(content, equipmentIds))
                total += item.ExtraDice;
            return total;
        }

        public static int LootPercent(GameContent content, IEnumerable<string> equipmentIds)
        {
            int total = 0;
            foreach (EquipmentDefinition item in Find(content, equipmentIds))
                total += item.LootPercent;
            return total;
        }

        // Najwyżej po jednej sztuce każdego przedmiotu i tylko to, co osada ma.
        public static bool CanTake(GameState state, IReadOnlyList<string> equipmentIds)
        {
            var seen = new HashSet<string>();
            foreach (string id in equipmentIds)
            {
                if (!seen.Add(id) || state.Content.FindEquipment(id) == null || state.Equipment.Count(id) < 1)
                    return false;
            }
            return true;
        }

        // Przedmiot, który powstanie dziś w warsztacie: wybrany przez gracza, a bez wyboru pierwszy z treści.
        public static EquipmentDefinition WorkshopItem(GameState state)
        {
            EquipmentDefinition selected = state.Content.FindEquipment(state.WorkshopItemId);
            if (selected != null)
                return selected;
            return state.Content.Equipment.Count > 0 ? state.Content.Equipment[0] : null;
        }

        private static IEnumerable<EquipmentDefinition> Find(GameContent content, IEnumerable<string> equipmentIds)
        {
            foreach (string id in equipmentIds)
            {
                EquipmentDefinition item = content.FindEquipment(id);
                if (item != null)
                    yield return item;
            }
        }
    }
}
