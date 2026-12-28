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
                parts.Add($"rozwiazuje tez raz na wyprawe: {solved}");
            return parts.Count > 0 ? string.Join(", ", parts) : "bez dzialania";
        }

        // Podpowiedź części pod wybranym przedmiotem: nazwa i co da jako ulepszenie.
        public static string UpgradeTooltip(GameState state, string partId)
        {
            PartDefinition part = state.Content.FindPart(partId);
            return $"<b>{part.Name}</b> (w osadzie {state.Parts.Count(partId)})\n{UpgradeEffect(state.Content, part)}";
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
                parts.Add("po mapowaniu widac lup w sasiednich sektorach");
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

        public static string EntryName(GameContent content, WorkshopEntry entry)
        {
            switch (entry.Kind)
            {
                case WorkshopEntryKind.Part: return PartName(content, entry.Id);
                case WorkshopEntryKind.PartSchematic: return $"Schemat: {PartName(content, entry.Id)}";
                case WorkshopEntryKind.ItemSchematic: return $"Schemat: {content.FindEquipment(entry.Id).Name}";
                default: return content.FindEquipment(entry.Id).Name;
            }
        }

        // Liczba w rogu ikony: ile sztuk ma osada (schemat działa bez końca, więc bez liczby).
        public static int EntryCount(GameState state, WorkshopEntry entry)
        {
            return entry.IsSchematic ? 0 : entry.Kind == WorkshopEntryKind.Part ? state.Parts.Count(entry.Id) : state.Equipment.Count(entry.Id);
        }

        public static string PartDetails(GameState state, PartDefinition part)
        {
            return Lines(part.Description, PartUsesSections(state.Content, part));
        }

        // Przedmiot z dołożonymi ulepszeniami; ich działanie widać na miejscach, tu zmieniają się tylko użycia.
        public static string ItemDetails(GameState state, EquipmentDefinition item, IReadOnlyList<string> upgradePartIds)
        {
            int uses = EquipmentItem.BaseUses;
            foreach (string id in upgradePartIds)
                uses += state.Content.FindPart(id).ExtraUses;
            List<string> missing = WorkshopRules.MissingParts(state, item);
            string text = Lines(item.Description, Section("Co daje", $"{ItemEffect(state.Content, item)}\n{Uses(uses)}"),
                Section("Przepis", Recipe(state.Content, item)));
            if (missing.Count > 0)
                text = Lines(text, Section("Brakuje", $"<b>{PartNames(state.Content, missing)}</b>"));
            string owned = OwnedItems(state, item);
            return owned.Length > 0 ? Lines(text, Section("Gotowe w osadzie", owned)) : text;
        }

        // Gotowe sztuki leżące w osadzie, po linii na każdą: "Lina + Plotno (uzycia 1)".
        private static string OwnedItems(GameState state, EquipmentDefinition definition)
        {
            var lines = new List<string>();
            foreach (EquipmentItem item in state.Equipment.All)
            {
                if (item.Definition.Id == definition.Id)
                    lines.Add($"{ItemName(item)} (uzycia {item.UsesLeft})");
            }
            return string.Join("\n", lines);
        }

        public static string PartSchematicDetails(GameState state, PartDefinition part)
        {
            return Lines("Pozwala robic te czesc w Warsztacie, ile razy chcesz.", Section("Koszt", $"{PartCost(state)}, dzien pracy"),
                PartUsesSections(state.Content, part));
        }

        public static string ItemSchematicDetails(GameState state, EquipmentDefinition item)
        {
            return Lines($"Robiac ten przedmiot, masz +{state.Config.SchematicUpgradeSlots} miejsce na ulepszenie.",
                Section("Dotyczy przedmiotu", $"<b>{item.Name}</b>: {Recipe(state.Content, item)}"),
                Section("Ulepszenia", PartNames(state.Content, item.UpgradePartIds)));
        }

        // Z czego i jako co przyda się część: przepisy, ulepszane przedmioty i samo działanie ulepszenia.
        private static string PartUsesSections(GameContent content, PartDefinition part)
        {
            return Lines(Section("Z tego zrobisz", ItemNames(content, item => item.NeedsPart(part.Id))),
                Section("Ulepszy", $"{ItemNames(content, item => item.AcceptsUpgrade(part.Id))}\n{UiText.Bonus(UpgradeEffect(content, part))}"));
        }

        private static string ItemNames(GameContent content, System.Predicate<EquipmentDefinition> matches)
        {
            var names = new List<string>();
            foreach (EquipmentDefinition item in content.Equipment)
            {
                if (matches(item))
                    names.Add(item.Name);
            }
            return string.Join(", ", names);
        }

        private static string Section(string caption, string text)
        {
            return $"{UiStyle.Caption(caption)}\n{text}";
        }

        // Akapity oddzielone wolną linią.
        private static string Lines(params string[] paragraphs)
        {
            return string.Join("\n\n", paragraphs);
        }

        public static string UpgradesTitle(GameState state, EquipmentDefinition item)
        {
            string schematic = SchematicRules.Knows(state, SchematicKind.Item, item.Id)
                ? "  " + UiText.Bonus($"+{state.Config.SchematicUpgradeSlots} miejsce ze schematu") : "";
            return UiStyle.Caption("Ulepszenia") + schematic;
        }

        public const string EmptySlot = "Przeciagnij tu czesc";

        // Drut: która część z przepisu wróci; kliknięcie wybiera drugą.
        public static string ReturnPart(GameState state, string partId)
        {
            return $"Po ostatnim uzyciu wroci: {UiText.Bonus(PartName(state.Content, partId))}  {UiStyle.Secondary("kliknij, zeby zmienic")}";
        }

        public static string FilledSlot(GameState state, string partId)
        {
            PartDefinition part = state.Content.FindPart(partId);
            return $"<b>{part.Name}</b>: {UpgradeEffect(state.Content, part)}\n{UiStyle.Secondary("kliknij, zeby zdjac")}";
        }

        public static string BlockReasonText(GameState state, WorkshopOrder order, string partId, WorkshopBlockReason reason)
        {
            string part = partId != null ? PartName(state.Content, partId) : "";
            switch (reason)
            {
                case WorkshopBlockReason.None: return "";
                case WorkshopBlockReason.NotDayPhase: return "Zlecenie wybiera sie w fazie Dzien.";
                case WorkshopBlockReason.PartMissing: return "Do tego przedmiotu brakuje czesci.";
                case WorkshopBlockReason.UpgradeDoesNotFit: return $"{part} nie pasuje do: {OrderName(state, order)}.";
                case WorkshopBlockReason.UpgradeRepeated: return "To ulepszenie juz jest.";
                case WorkshopBlockReason.NoSparePart: return $"Nie zostanie wolna sztuka: {part}.";
                case WorkshopBlockReason.NoFreeSlot: return "Brak wolnego miejsca na ulepszenie.";
                case WorkshopBlockReason.NotEnoughMaterial: return $"Za malo surowca: potrzeba {OrderCost(state, order)}.";
                default: return "Tego nie da sie zrobic.";
            }
        }

        // Przycisk okna: co zrobi kliknięcie albo co zostało do zrobienia.
        public static string OrderButton(GameState state, WorkshopOrder order, bool chosen)
        {
            return chosen
                ? "Wybrane. Poloz kosc osadnika w kolumnie Warsztat"
                : $"Wybierz do zrobienia: {OrderName(state, order)}";
        }

        private static string OrderName(GameState state, WorkshopOrder order)
        {
            PartDefinition part = WorkshopRules.MadePart(state, order);
            return part != null ? part.Name : WorkshopRules.Item(state, order).Name;
        }

        private static string OrderCost(GameState state, WorkshopOrder order)
        {
            EquipmentDefinition item = WorkshopRules.Item(state, order);
            return item != null ? UiText.Amount(item.CostAmount, item.CostResource) : PartCost(state);
        }

        // Nagłówek kolumny Warsztatu: co powstanie dziś.
        public static string OrderLine(GameState state)
        {
            PartDefinition part = WorkshopRules.MadePart(state, state.WorkshopOrder);
            if (part != null)
                return $"{part.Name} >";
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
