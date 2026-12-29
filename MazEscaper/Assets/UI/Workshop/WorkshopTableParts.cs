using System.Collections.Generic;
using System.Linq;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: co z posiadanych części leży na stole warsztatu, a co jest już odłożone do robionego przedmiotu.
    /// Zmienia: nic (czyste funkcje na stanie gry i szkicu). Używane przez: WorkshopTableView, WorkshopTable.
    /// </summary>
    public static class WorkshopTableParts
    {
        public static EquipmentDefinition Item(GameState state, WorkshopDraft draft)
        {
            return state.Content.FindEquipment(draft.Entry.Id);
        }

        // Część z przepisu jest odłożona, gdy osada ma choć jedną, także wtedy, gdy brakuje jeszcze drugiej.
        public static bool InRecipe(GameState state, WorkshopDraft draft, string partId)
        {
            return Item(state, draft).NeedsPart(partId) && state.Parts.Count(partId) > 0;
        }

        // Ile sztuk leży luzem na płachcie.
        public static int Loose(GameState state, WorkshopDraft draft, string partId)
        {
            return state.Parts.Count(partId) - (InRecipe(state, draft, partId) ? 1 : 0) - draft.Upgrades.Count(id => id == partId);
        }

        // Miejsca na ulepszenia u osoby, która teraz ma to zrobić; gdy nikt nie może, zostają tylko te już zajęte.
        public static int Slots(GameState state, WorkshopDraft draft)
        {
            int? crafter = draft.Crafter(state);
            int slots = crafter.HasValue ? WorkshopRules.UpgradeSlots(state, AssignmentRules.FindResident(state, crafter.Value), Item(state, draft)) : 0;
            return System.Math.Max(slots, draft.Upgrades.Count);
        }

        // Wybór osoby: ulepszenia, które się u niej nie mieszczą, wracają na płachtę.
        public static void ChooseCrafter(GameState state, WorkshopDraft draft, int residentId)
        {
            int slots = WorkshopRules.UpgradeSlots(state, AssignmentRules.FindResident(state, residentId), Item(state, draft));
            while (draft.Upgrades.Count > slots)
                draft.ToggleUpgrade(state, draft.Upgrades[draft.Upgrades.Count - 1]);
            draft.ChooseCrafter(residentId);
        }

        // Skąd jest miejsce o tym numerze: pierwsze ma każdy, następne daje schemat, a potem cecha osoby.
        public static string SlotSource(GameState state, WorkshopDraft draft, int index)
        {
            int everyone = state.Config.WorkshopUpgradeSlots;
            if (index < everyone)
                return "ma każdy";
            if (SchematicRules.Knows(state, SchematicKind.Item, draft.Entry.Id) && index < everyone + state.Config.SchematicUpgradeSlots)
                return "daje schemat";
            int? crafter = draft.Crafter(state);
            return crafter.HasValue ? $"daje {AssignmentRules.FindResident(state, crafter.Value).Name}" : "";
        }

        // Kto zmieści więcej ulepszeń niż reszta, np. "Tomek zmieści 2 ulepszenia, reszta po 1".
        public static string SlotsByPerson(GameState state, WorkshopDraft draft)
        {
            var people = ExpeditionRules.AtHome(state).Select(resident => (resident.Name, slots: WorkshopRules.UpgradeSlots(state, resident, Item(state, draft)))).ToList();
            if (people.Count == 0)
                return "";
            int least = people.Min(person => person.slots);
            var better = people.Where(person => person.slots > least).ToList();
            return better.Count == 0
                ? $"Każdy zmieści {Upgrades(least)}"
                : $"{string.Join(", ", better.Select(person => $"{person.Name} zmieści {Upgrades(person.slots)}"))}, reszta po {least}";
        }

        private static string Upgrades(int count)
        {
            return count == 1 ? "1 ulepszenie" : $"{count} ulepszenia";
        }

        // Karty przedmiotów: najpierw te, na które są części.
        public static List<TileContent> Cards(GameState state, WorkshopDraft draft)
        {
            return state.Content.Equipment
                .Select(item => (item, missing: WorkshopRules.MissingParts(state, item).Count))
                .OrderBy(entry => entry.missing)
                .Select(entry => new TileContent
                {
                    Key = entry.item.Id, IconId = entry.item.Id, Name = entry.item.Name, Enabled = entry.missing == 0, Selected = entry.item.Id == draft.Entry.Id
                }).ToList();
        }
    }
}
