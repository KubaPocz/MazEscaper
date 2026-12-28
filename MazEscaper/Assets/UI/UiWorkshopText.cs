using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty Warsztatu, części i przedmiotów (GDD 4.10): okno Warsztatu, magazyn części, wyposażenie wyprawy.
    /// Działanie przedmiotu w zdarzeniach bierze z treści gry (opcje, które go przyjmują), więc opis nie rozjedzie się z zasadami.
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiWorkshopText
    {
        // ---------- części ----------

        // Co daje część dołożona jako ulepszenie, np. "+1 uzycie".
        public static string UpgradeEffect(GameContent content, PartDefinition part)
        {
            var parts = new List<string>();
            if (part.ExtraUses > 0)
                parts.Add($"+{part.ExtraUses} uzycie");
            if (part.ReturnsRecipePart)
                parts.Add("po ostatnim uzyciu wraca jedna z czesci");
            if (part.FreesCrewSlot)
                parts.Add("nie zajmuje miejsca na przedmiot");
            if (part.StressReliefPerDay > 0)
                parts.Add($"-{part.StressReliefPerDay}% stresu dziennie dla kazdego w ekipie");
            if (part.ExtraTime > 0)
                parts.Add($"+{part.ExtraTime} czasu misji");
            if (part.RevealsSurprises)
                parts.Add("niespodzianki widac od startu wyprawy");
            string solved = string.Join(", ", EventNames(content, option => option.UpgradePartId == part.Id));
            if (solved.Length > 0)
                parts.Add($"rozwiazuje tez: {solved} (-1 uzycie)");
            return parts.Count > 0 ? string.Join(", ", parts) : "bez dzialania";
        }

        public static string PartNames(GameContent content, IEnumerable<string> partIds, string separator = ", ")
        {
            var names = new List<string>();
            foreach (string id in partIds)
                names.Add(PartName(content, id));
            return string.Join(separator, names);
        }

        public static string PartName(GameContent content, string partId)
        {
            PartDefinition part = content.FindPart(partId);
            return part != null ? part.Name : partId;
        }

        // Lista posiadanych części do podpowiedzi zasobów: "Drut 2, Hak 1" albo "brak".
        public static string OwnedParts(GameState state)
        {
            var names = new List<string>();
            foreach (KeyValuePair<string, int> part in state.Parts.All)
            {
                if (part.Value > 0)
                    names.Add($"{PartName(state.Content, part.Key)} {part.Value}");
            }
            return names.Count > 0 ? string.Join(", ", names) : "brak";
        }

        // ---------- przedmioty ----------

        // Działanie przedmiotu bez ulepszeń.
        public static string ItemEffect(GameContent content, EquipmentDefinition item)
        {
            var parts = new List<string>();
            if (item.ExtraTime > 0)
                parts.Add($"+{item.ExtraTime} czasu misji");
            if (item.LootPercent > 0)
                parts.Add($"+{item.LootPercent}% zebranych surowcow");
            if (item.ScoutsNeighbours)
                parts.Add("po mapowaniu widac lup w sasiednich strefach");
            if (item.StopsWound)
                parts.Add("zatrzymuje jedna rane");
            if (item.NightRest)
                parts.Add("nocleg bez Zmeczenia i dodatkowego stresu");
            List<string> solved = EventNames(content, option => option.AcceptsEquipment(item.Id));
            if (solved.Count > 0)
                parts.Add($"rozwiazuje: {string.Join(" albo ", solved)}");
            return string.Join(", ", parts);
        }

        // Działanie gotowej sztuki razem z ulepszeniami i użyciami, do podpowiedzi.
        public static string ItemTooltip(GameState state, EquipmentItem item)
        {
            var lines = new List<string> { $"<b>{ItemName(item)}</b>", ItemEffect(state.Content, item.Definition), Uses(item.UsesLeft) };
            foreach (PartDefinition upgrade in item.Upgrades)
                lines.Add(UiText.Bonus($"{upgrade.Name}: {UpgradeEffect(state.Content, upgrade)}"));
            if (item.ReturnPart != null)
                lines.Add($"Odzyskasz: {item.ReturnPart.Name}");
            return string.Join("\n", lines);
        }

        // "Latarka + Blacha": przedmiot z ulepszeniami w nazwie.
        public static string ItemName(EquipmentItem item)
        {
            string name = item.Name;
            foreach (PartDefinition upgrade in item.Upgrades)
                name += " + " + upgrade.Name;
            return name;
        }

        public static string Uses(int uses)
        {
            return $"Uzycia: {(uses > EquipmentItem.BaseUses ? UiText.Bonus(uses.ToString()) : uses.ToString())}";
        }

        // "Zarowka + Drut + 6 drewna".
        public static string Recipe(GameContent content, EquipmentDefinition item)
        {
            return $"{PartNames(content, item.RecipePartIds, " + ")} + {UiText.Amount(item.CostAmount, item.CostResource)}";
        }

        // ---------- schematy ----------

        // Co daje schemat, np. "schemat czesci: mozna ja robic w Warsztacie".
        public static string SchematicEffect(GameState state, Schematic schematic)
        {
            return schematic.Kind == SchematicKind.Item
                ? $"schemat przedmiotu: +{state.Config.SchematicUpgradeSlots} miejsce na ulepszenie"
                : "schemat czesci: mozna ja robic w Warsztacie";
        }

        public static string PartCost(GameState state)
        {
            return $"{UiText.Amount(state.Config.SchematicPartWood, ResourceType.Wood)} i {UiText.Amount(state.Config.SchematicPartStone, ResourceType.Stone)}";
        }

        // ---------- okno Warsztatu ----------

        public static string Materials(GameState state)
        {
            return $"{UiText.ResourceName(ResourceType.Wood)} <b>{state.Storehouse.Get(ResourceType.Wood).CurrentAmount}</b> · "
                + $"{UiText.ResourceName(ResourceType.Stone)} <b>{state.Storehouse.Get(ResourceType.Stone).CurrentAmount}</b>";
        }

        // Co warto wiedzieć pod listą zakładki.
        public static string TabNote(WorkshopTab tab)
        {
            switch (tab)
            {
                case WorkshopTab.Repair: return "Przedmiot, ktory straci ostatnie uzycie, przepada. Napraw go wczesniej.";
                case WorkshopTab.Schematics: return "Schematy leza w Skrytkach rzemieslnika. Z kazdej ekipa zabiera jeden z dwoch.\n\n"
                    + "<b>Schemat czesci:</b> mozesz ja wykonac w Warsztacie.\n<b>Schemat przedmiotu:</b> miejsce na jeszcze jedno ulepszenie.";
                default: return "";
            }
        }

        // Krótko, do czego jest przedmiot, na liście: "+4 czasu misji, Ciemny korytarz".
        public static string Purpose(GameContent content, EquipmentDefinition item)
        {
            var parts = new List<string>();
            if (item.ExtraTime > 0)
                parts.Add($"+{item.ExtraTime} czasu misji");
            if (item.LootPercent > 0)
                parts.Add($"+{item.LootPercent}% ze zbierania");
            if (item.ScoutsNeighbours)
                parts.Add("widac sasiednie strefy");
            if (item.StopsWound)
                parts.Add("zatrzymuje rane");
            if (item.NightRest)
                parts.Add("nocleg bez Zmeczenia");
            parts.AddRange(EventNames(content, option => option.AcceptsEquipment(item.Id)));
            return string.Join(", ", parts);
        }

        // Działanie części jako ulepszenia w dwóch, trzech słowach (kafelek wyboru).
        public static string UpgradeShort(GameContent content, PartDefinition part)
        {
            if (part.ExtraUses > 0)
                return $"+{part.ExtraUses} uzycie";
            if (part.ReturnsRecipePart)
                return "odda czesc";
            if (part.FreesCrewSlot)
                return "nie zajmuje miejsca";
            if (part.StressReliefPerDay > 0)
                return $"-{part.StressReliefPerDay}% stresu";
            if (part.ExtraTime > 0)
                return $"+{part.ExtraTime} czasu misji";
            if (part.RevealsSurprises)
                return "widac niespodzianki";
            return "tez " + string.Join(", ", EventNames(content, option => option.UpgradePartId == part.Id));
        }

        public static string UseCount(int uses)
        {
            return uses == 1 ? "1 uzycie" : uses < 5 ? $"{uses} uzycia" : $"{uses} uzyc";
        }

        // Czy da się go zrobić teraz, a jak nie, czego brakuje.
        public static string RecipeState(GameState state, EquipmentDefinition item)
        {
            List<string> missing = WorkshopRules.MissingParts(state, item);
            return missing.Count == 0 ? UiText.Colored(UiColors.PositiveStatusHex, "mozesz zrobic teraz")
                : UiText.Colored(UiColors.WarningHex, $"brakuje: {PartNames(state.Content, missing)}");
        }

        // "Lina + Plotno".
        public static string WithUpgrades(GameContent content, EquipmentDefinition item, IReadOnlyList<string> upgradePartIds)
        {
            return upgradePartIds.Count > 0 ? $"{item.Name} + {PartNames(content, upgradePartIds, " + ")}" : item.Name;
        }

        public static string BlockReasonText(GameState state, WorkshopOrder order, WorkshopBlockReason reason)
        {
            switch (reason)
            {
                case WorkshopBlockReason.None: return "";
                case WorkshopBlockReason.NotDayPhase: return "Pracowac mozna tylko w fazie Dzien";
                case WorkshopBlockReason.PartMissing: return "Brakuje czesci";
                case WorkshopBlockReason.NotEnoughMaterial: return $"Za malo surowca: potrzeba {OrderCost(state, order)}";
                default: return "Tego nie da sie zrobic";
            }
        }

        private static string OrderCost(GameState state, WorkshopOrder order)
        {
            EquipmentDefinition item = WorkshopRules.Item(state, order);
            return item != null ? UiText.Amount(item.CostAmount, item.CostResource) : PartCost(state);
        }

        // "Lina i Lom, masz wszystkie czesci"; puste, gdy nic nie da się zrobić.
        public static string ReadyLine(GameState state)
        {
            List<WorkshopEntry> ready = WorkshopCatalog.Ready(state);
            return ready.Count == 0 ? ""
                : $"{UiText.Listed(ready.ConvertAll(entry => state.Content.FindEquipment(entry.Id).Name))}, masz wszystkie czesci";
        }

        // Nagłówek kolumny Warsztatu: co powstanie dziś.
        public static string OrderLine(GameState state)
        {
            PartDefinition part = WorkshopRules.MadePart(state, state.WorkshopOrder);
            if (part != null)
                return $"{part.Name} >";
            EquipmentItem repaired = WorkshopRules.Repaired(state, state.WorkshopOrder);
            if (repaired != null)
                return $"naprawa: {repaired.Name} >";
            EquipmentDefinition item = WorkshopRules.Item(state, state.WorkshopOrder);
            if (item == null)
                return "wybierz >";
            int upgrades = state.WorkshopOrder.UpgradePartIds.Count;
            return $"{item.Name}{(upgrades > 0 ? $" +{upgrades}" : "")} >";
        }

        // Zdarzenia, w których jakaś opcja spełnia warunek, w kolejności treści gry.
        private static List<string> EventNames(GameContent content, System.Predicate<ExpeditionOptionDefinition> matches)
        {
            var names = new List<string>();
            foreach (ExpeditionEventDefinition definition in content.ExpeditionEvents)
            {
                foreach (ExpeditionOptionDefinition option in definition.Options)
                {
                    if (matches(option))
                    {
                        names.Add(definition.Name);
                        break;
                    }
                }
            }
            return names;
        }
    }
}
