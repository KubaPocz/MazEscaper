using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: prawy panel okna Warsztatu dla wybranego wiersza: przepis z tym, co jest i czego brakuje, skąd wziąć brak,
    /// działanie, ulepszenia, kto to zrobi i przycisk z powodem, gdy nie można. Zmienia: nic. Używane przez: WorkshopView.
    /// </summary>
    public static class WorkshopDetailsBuilder
    {
        // Ikona surowca w przepisie (młotek, jak na karcie budowy).
        private const string MaterialIcon = "workshop";
        private const string Have = "masz";
        private const string Lack = "brakuje";

        public static WorkshopDetails Build(GameState state, WorkshopDraft draft)
        {
            switch (draft.Entry.Kind)
            {
                case WorkshopEntryKind.Repair: return Repair(state, draft);
                case WorkshopEntryKind.PartSchematic: return PartSchematic(state, draft);
                case WorkshopEntryKind.ItemSchematic: return ItemSchematic(state, draft);
                default: return Item(state, draft);
            }
        }

        // Zakładka bez wierszy: tylko wyjaśnienie, skąd się to bierze.
        public static WorkshopDetails Empty(WorkshopTab tab)
        {
            return tab == WorkshopTab.Repair
                ? new WorkshopDetails { IconId = MaterialIcon, Title = "Nie ma czego naprawiać", Description = "W osadzie nie leży żaden gotowy przedmiot." }
                : new WorkshopDetails { IconId = UiItemIcons.Schematic, Title = "Nie znasz jeszcze schematów", Description = "Ekipa znajdzie je w Skrytce rzemieślnika." };
        }

        // ---------- przedmiot ----------

        private static WorkshopDetails Item(GameState state, WorkshopDraft draft)
        {
            EquipmentDefinition item = state.Content.FindEquipment(draft.Entry.Id);
            List<string> missing = WorkshopRules.MissingParts(state, item);
            int uses = EquipmentItem.BaseUses;
            foreach (string id in draft.Upgrades)
                uses += state.Content.FindPart(id).ExtraUses;
            var details = new WorkshopDetails
            {
                IconId = item.Id, Title = item.Name, Description = item.Description, Badge = UiText.Bonus(UiWorkshopText.UseCount(uses)),
                Recipe = Recipe(state, item), Effect = UiWorkshopText.ItemEffect(state.Content, item)
            };
            if (missing.Count > 0)
            {
                PartSource source = PartSource.Find(state, missing[0]);
                details.SourceTitle = $"Skąd wziąć: {UiWorkshopText.PartName(state.Content, missing[0])}?";
                details.SourceText = source.Text;
                details.SourceSectorId = source.SectorId;
                details.UpgradesTitle = $"Ulepszenia, gdy będziesz robić: {UiWorkshopText.PartNames(state.Content, item.UpgradePartIds)}";
                details.Button = $"Brakuje: {UiWorkshopText.PartNames(state.Content, missing)}";
                return details;
            }
            int slots = System.Math.Max(WorkshopRules.UpgradeSlots(state, item), draft.Upgrades.Count);
            details.UpgradesTitle = $"Ulepszenie (możesz pominąć): {draft.Upgrades.Count} z {slots}{ExtraSlots(state, item)}";
            foreach (string id in item.UpgradePartIds)
                details.Upgrades.Add(Upgrade(state, draft, item, id));
            string returned = draft.ToOrder(state).ReturnPartId;
            if (returned != null)
                details.ReturnPart = $"Po ostatnim użyciu wróci: {UiText.Bonus(UiWorkshopText.PartName(state.Content, returned))} (kliknij, żeby zmienić)";
            AddCrafters(state, draft, details);
            AddButton(state, draft, details, "Zrób: " + UiWorkshopText.WithUpgrades(state.Content, item, draft.Upgrades));
            return details;
        }

        // Skąd dodatkowe miejsca na ulepszenia: osoba i schemat.
        private static string ExtraSlots(GameState state, EquipmentDefinition item)
        {
            var sources = new List<string>();
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (HasExtraSlot(resident))
                {
                    sources.Add(resident.Name);
                    break;
                }
            }
            if (SchematicRules.Knows(state, SchematicKind.Item, item.Id))
                sources.Add("schemat");
            return sources.Count > 0 ? $", dodatkowe miejsce daje {string.Join(" i ", sources)}" : "";
        }

        private static TileContent Upgrade(GameState state, WorkshopDraft draft, EquipmentDefinition item, string partId)
        {
            PartDefinition part = state.Content.FindPart(partId);
            bool chosen = Contains(draft.Upgrades, partId);
            WorkshopBlockReason reason = chosen ? WorkshopBlockReason.None : draft.UpgradeBlockReason(state, partId);
            bool owned = chosen || WorkshopRules.SpareParts(state, item, draft.Upgrades, partId) > 0;
            return new TileContent
            {
                Key = partId, IconId = partId, Name = part.Name, Selected = chosen, Enabled = reason == WorkshopBlockReason.None,
                Note = owned ? UiText.Bonus(UiWorkshopText.UpgradeShort(state.Content, part)) : state.Parts.Count(partId) > 0 ? "idzie na przepis" : "nie masz"
            };
        }

        private static List<RecipeBox> Recipe(GameState state, EquipmentDefinition item)
        {
            var boxes = new List<RecipeBox>();
            foreach (string id in item.RecipePartIds)
                boxes.Add(PartBox(state, id, boxes.Count > 0 ? "+" : ""));
            boxes.Add(MaterialBox(state, item.CostAmount, item.CostResource, "+"));
            return boxes;
        }

        private static RecipeBox PartBox(GameState state, string partId, string separator)
        {
            bool owned = state.Parts.Count(partId) > 0;
            return new RecipeBox { IconId = partId, Name = UiWorkshopText.PartName(state.Content, partId), Owned = owned, Note = owned ? Have : Lack, Separator = separator };
        }

        private static RecipeBox MaterialBox(GameState state, int amount, ResourceType resource, string separator)
        {
            bool owned = state.Storehouse.Get(resource).CurrentAmount >= amount;
            return new RecipeBox { IconId = resource == ResourceType.Wood ? "wood" : "stone", Name = UiText.Amount(amount, resource), Owned = owned, Note = owned ? Have : Lack, Separator = separator };
        }

        // ---------- naprawa ----------

        private static WorkshopDetails Repair(GameState state, WorkshopDraft draft)
        {
            EquipmentItem item = state.Equipment.Find(draft.Entry.ItemId);
            var details = new WorkshopDetails
            {
                IconId = item.Definition.Id, Title = item.IsUsed ? $"Naprawa: {UiWorkshopText.ItemName(item)}" : UiWorkshopText.ItemName(item),
                Description = item.Definition.Description, Effect = UiWorkshopText.ItemEffect(state.Content, item.Definition)
            };
            foreach (PartDefinition upgrade in item.Upgrades)
                details.Useful.Add(new TileContent { Key = upgrade.Id, IconId = upgrade.Id, Name = upgrade.Name, Note = UiText.Bonus(UiWorkshopText.UpgradeShort(state.Content, upgrade)) });
            details.UsefulTitle = details.Useful.Count > 0 ? "Ulepszenia" : "";
            if (!item.IsUsed)
            {
                details.Badge = UiText.Bonus(UiWorkshopText.UseCount(item.UsesLeft));
                details.Button = "Nie trzeba naprawiać";
                return details;
            }
            details.Uses = $"Teraz {UiText.Colored(UiColors.WarningHex, UiWorkshopText.UseCount(item.UsesLeft))}, po naprawie {UiText.Bonus(UiWorkshopText.UseCount(item.MaxUses))}. Kosztuje jedną część z przepisu:";
            string chosen = draft.ToOrder(state).RepairPartId;
            foreach (string id in item.Definition.RecipePartIds)
            {
                RecipeBox box = PartBox(state, id, details.Recipe.Count > 0 ? "albo" : "");
                box.PartId = id;
                box.Selected = box.Owned && id == chosen;
                details.Recipe.Add(box);
            }
            if (state.Parts.Count(chosen) == 0)
            {
                var sources = new List<string>();
                foreach (string id in item.Definition.RecipePartIds)
                {
                    PartSource source = PartSource.Find(state, id);
                    sources.Add($"{UiWorkshopText.PartName(state.Content, id)}: {source.Text}");
                    details.SourceSectorId = details.SourceSectorId ?? source.SectorId;
                }
                details.SourceTitle = "Skąd wziąć część?";
                details.SourceText = string.Join("\n", sources);
                details.Button = "Brakuje części do naprawy";
                return details;
            }
            AddCrafters(state, draft, details);
            AddButton(state, draft, details, $"Napraw: {item.Name}");
            return details;
        }

        // ---------- schematy ----------

        private static WorkshopDetails PartSchematic(GameState state, WorkshopDraft draft)
        {
            PartDefinition part = state.Content.FindPart(draft.Entry.Id);
            var details = new WorkshopDetails
            {
                IconId = part.Id, Title = $"Schemat: {part.Name}", Description = "Dzięki niemu można wykonać tę część na miejscu.", Badge = UiText.Bonus("1 sztuka"),
                Recipe = new List<RecipeBox>
                {
                    MaterialBox(state, state.Config.SchematicPartWood, ResourceType.Wood, ""),
                    MaterialBox(state, state.Config.SchematicPartStone, ResourceType.Stone, "+")
                },
                UsefulTitle = "Do czego się przyda",
                Warning = state.PartKinds.Contains(part.Id) ? "" : $"W tej grze {part.Name} nie leży nigdzie w labiryncie. To jedyny sposób, żeby ją mieć."
            };
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                List<string> missing = WorkshopRules.MissingParts(state, item);
                if (missing.Count == 1 && missing[0] == part.Id)
                    details.Useful.Add(WorkshopRows.Line(item, UiText.Colored(UiColors.PositiveStatusHex, "będzie komplet części")));
            }
            foreach (EquipmentItem item in state.Equipment.All)
            {
                if (item.IsUsed && item.Definition.NeedsPart(part.Id))
                    details.Useful.Add(WorkshopRows.Line(item.Definition, UiText.Colored(UiColors.PositiveStatusHex, "naprawa")));
            }
            if (details.Useful.Count == 0)
            {
                foreach (EquipmentDefinition item in state.Content.Equipment)
                {
                    if (item.NeedsPart(part.Id))
                        details.Useful.Add(WorkshopRows.Line(item, UiWorkshopText.RecipeState(state, item)));
                }
            }
            AddCrafters(state, draft, details);
            AddButton(state, draft, details, $"Zrób: {part.Name}");
            return details;
        }

        private static WorkshopDetails ItemSchematic(GameState state, WorkshopDraft draft)
        {
            EquipmentDefinition item = state.Content.FindEquipment(draft.Entry.Id);
            return new WorkshopDetails
            {
                IconId = item.Id, Title = $"Schemat: {item.Name}", Description = $"Robiąc ten przedmiot, dołożysz o {state.Config.SchematicUpgradeSlots} ulepszenie więcej.",
                Badge = UiText.Bonus($"+{state.Config.SchematicUpgradeSlots} ulepszenie"), Recipe = Recipe(state, item),
                Effect = UiWorkshopText.ItemEffect(state.Content, item), Button = $"Przejdź do: {item.Name}", CanClick = true
            };
        }

        // ---------- osoba i przycisk ----------

        private static void AddCrafters(GameState state, WorkshopDraft draft, WorkshopDetails details)
        {
            if (state.Phase != Phase.Day)
                return;
            details.CraftersTitle = "Kto to zrobi? Zajmie mu to cały dzień";
            WorkshopOrder order = draft.ToOrder(state);
            int? crafter = draft.Crafter(state);
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                AssignBlockReason reason = WorkshopRules.CrafterBlockReason(state, order, resident.Id);
                details.Crafters.Add(new TileContent
                {
                    Key = resident.Id.ToString(), Portrait = UiPortraits.Of(state, resident.Id), Name = resident.Name, Selected = crafter == resident.Id, Enabled = reason == AssignBlockReason.None,
                    Note = CrafterNote(state, resident, reason)
                });
            }
        }

        private static string CrafterNote(GameState state, Resident resident, AssignBlockReason reason)
        {
            switch (reason)
            {
                case AssignBlockReason.None:
                case AssignBlockReason.NotEnoughResources:
                    if (HasExtraSlot(resident))
                        return UiText.Bonus("+1 ulepszenie");
                    int dice = DiceRules.Count(state, resident.Id);
                    return dice == 1 ? "1 kość" : $"{dice} kości";
                case AssignBlockReason.HasWork: return "ma już pracę";
                case AssignBlockReason.DayOff: return "ma dzień wolny";
                case AssignBlockReason.NeedsCraftsman: return "za dużo ulepszeń";
                case AssignBlockReason.NoFreeDice: return "brak kości";
                default: return "nie może";
            }
        }

        private static void AddButton(GameState state, WorkshopDraft draft, WorkshopDetails details, string action)
        {
            WorkshopOrder order = draft.ToOrder(state);
            WorkshopBlockReason reason = WorkshopRules.BlockReason(state, order);
            int? crafter = draft.Crafter(state);
            if (reason != WorkshopBlockReason.None)
            {
                details.Button = UiWorkshopText.BlockReasonText(state, order, reason);
                return;
            }
            if (crafter == null)
            {
                details.Button = "Nikt nie ma dziś wolnego dnia";
                return;
            }
            string who = AssignmentRules.FindResident(state, crafter.Value).Name;
            bool chosen = order.SameAs(state.WorkshopOrder) && WorkshopRules.Crafter(state)?.Id == crafter;
            details.Button = chosen ? $"Wybrane na dziś, robi {who}" : $"{action}, robi {who}";
            details.CanClick = !chosen;
        }

        private static bool HasExtraSlot(Resident resident)
        {
            foreach (TraitDefinition trait in resident.Traits)
            {
                if (trait.WorkshopUpgradeSlots > 0)
                    return true;
            }
            return false;
        }

        private static bool Contains(IReadOnlyList<string> ids, string id)
        {
            foreach (string other in ids)
            {
                if (other == id)
                    return true;
            }
            return false;
        }
    }
}
