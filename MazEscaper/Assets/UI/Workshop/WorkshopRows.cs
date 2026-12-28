using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: listy po lewej stronie okna Warsztatu i pasek części nad nimi, gotowe do pokazania.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: WorkshopView.
    /// </summary>
    public static class WorkshopRows
    {
        public static List<WorkshopSection> Sections(GameState state, WorkshopTab tab, WorkshopEntry selected, bool showAll)
        {
            var sections = new List<WorkshopSection>();
            switch (tab)
            {
                case WorkshopTab.Repair:
                    Add(sections, "Gotowe przedmioty", UiColors.MutedHex, WorkshopCatalog.Owned(state), state, selected);
                    break;
                case WorkshopTab.Schematics:
                    Add(sections, "Poznane schematy", UiColors.MutedHex, WorkshopCatalog.Schematics(state), state, selected);
                    break;
                default:
                    Add(sections, "Mozesz zrobic teraz", UiColors.PositiveStatusHex, WorkshopCatalog.Items(state, 0), state, selected);
                    List<WorkshopEntry> missing = WorkshopCatalog.Items(state, 1);
                    string count = missing.Count == 1 ? "1 przedmiot" : missing.Count < 5 ? $"{missing.Count} przedmioty" : $"{missing.Count} przedmiotow";
                    if (!showAll && missing.Count > WorkshopCatalog.MissingShown)
                        missing = missing.GetRange(0, WorkshopCatalog.MissingShown);
                    Add(sections, $"Brakuje jednej czesci: {count}", UiColors.WarningHex, missing, state, selected);
                    if (showAll)
                        Add(sections, "Brakuje dwoch czesci", UiColors.MutedHex, WorkshopCatalog.Items(state, EquipmentDefinition.RecipeParts), state, selected);
                    break;
            }
            return sections;
        }

        // Ile przedmiotów kryje przycisk "Pokaz pozostale".
        public static int HiddenCount(GameState state)
        {
            int oneMissing = WorkshopCatalog.Items(state, 1).Count;
            return System.Math.Max(0, oneMissing - WorkshopCatalog.MissingShown)
                + WorkshopCatalog.Items(state, EquipmentDefinition.RecipeParts).Count;
        }

        private static void Add(List<WorkshopSection> sections, string title, string hex, List<WorkshopEntry> entries, GameState state, WorkshopEntry selected)
        {
            if (entries.Count == 0)
                return;
            sections.Add(new WorkshopSection { Title = UiText.Colored(hex, title), Rows = entries.ConvertAll(entry => Row(state, entry, entry.Equals(selected))) });
        }

        private static WorkshopRow Row(GameState state, WorkshopEntry entry, bool selected)
        {
            var row = new WorkshopRow { Entry = entry, IconId = entry.Id, Selected = selected };
            EquipmentDefinition item = state.Content.FindEquipment(entry.Id);
            switch (entry.Kind)
            {
                case WorkshopEntryKind.Repair:
                    EquipmentItem owned = state.Equipment.Find(entry.ItemId);
                    row.Name = UiWorkshopText.ItemName(owned);
                    row.Note = !owned.IsUsed ? "jeszcze nieuzywany"
                        : owned.MaxUses - owned.UsesLeft == 1 ? "zuzyty raz" : $"zuzyty {owned.MaxUses - owned.UsesLeft} razy";
                    row.Uses = owned.UsesLeft;
                    row.MaxUses = owned.MaxUses;
                    row.Status = UiText.Colored(owned.IsUsed ? UiColors.WarningHex : UiColors.SoftHex, $"{owned.UsesLeft} z {owned.MaxUses}");
                    break;
                case WorkshopEntryKind.PartSchematic:
                    row.Name = UiWorkshopText.PartName(state.Content, entry.Id);
                    row.Note = "schemat czesci";
                    row.Status = UiText.Colored(UiColors.PositiveStatusHex, "mozna robic");
                    break;
                case WorkshopEntryKind.ItemSchematic:
                    row.Name = item.Name;
                    row.Note = "schemat przedmiotu";
                    row.Status = UiText.Bonus($"+{state.Config.SchematicUpgradeSlots} ulepszenie");
                    break;
                default:
                    row.Name = item.Name;
                    row.Note = UiWorkshopText.Purpose(state.Content, item);
                    foreach (string part in item.RecipePartIds)
                        row.Parts.Add((part, state.Parts.Count(part) > 0));
                    List<string> missing = WorkshopRules.MissingParts(state, item);
                    row.Status = missing.Count == 0 ? UiText.Colored(UiColors.PositiveStatusHex, "gotowe czesci")
                        : UiText.Colored(UiColors.WarningHex, UiWorkshopText.PartNames(state.Content, missing));
                    break;
            }
            return row;
        }

        // ---------- pasek części ----------

        public static List<TileContent> Parts(GameState state, string selectedPartId)
        {
            var tiles = new List<TileContent>();
            foreach (PartDefinition part in state.Content.Parts)
            {
                int count = state.Parts.Count(part.Id);
                tiles.Add(new TileContent { Key = part.Id, IconId = part.Id, Name = part.Name, Note = $"{count} szt.", Selected = part.Id == selectedPartId, Enabled = count > 0 });
            }
            return tiles;
        }

        public static PartPage Part(GameState state, string partId)
        {
            PartDefinition part = state.Content.FindPart(partId);
            var page = new PartPage
            {
                IconId = part.Id, Title = part.Name, Description = part.Description, Stock = Stock(state, part.Id),
                Effect = UiWorkshopText.UpgradeEffect(state.Content, part)
            };
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (item.NeedsPart(part.Id))
                    page.MakesTiles.Add(Line(item, UiWorkshopText.RecipeState(state, item)));
                if (item.AcceptsUpgrade(part.Id))
                    page.UpgradesTiles.Add(Line(item, item.UpgradeNote(part.Id)));
            }
            return page;
        }

        private static string Stock(GameState state, string partId)
        {
            int count = state.Parts.Count(partId);
            string owned = count == 0 ? "Nie masz ani jednej sztuki." : count == 1 ? "Masz 1 sztuke." : count < 5 ? $"Masz {count} sztuki." : $"Masz {count} sztuk.";
            return $"{owned} {PartSource.Find(state, partId).Text}";
        }

        internal static TileContent Line(EquipmentDefinition item, string note)
        {
            return new TileContent { Key = item.Id, IconId = item.Id, Name = item.Name, Note = note };
        }
    }
}
