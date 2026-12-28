using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Okno Warsztatu (GDD 4.10): listy w zakładkach, szkic zlecenia z osobą, prawy panel, strona części i ikony.
    public class WorkshopWindowTests
    {
        private static GameState DayState(params string[] parts)
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Storehouse.Wood.AddResource(50);
            state.Storehouse.Stone.AddResource(50);
            foreach (string part in parts)
                state.Parts.Add(part);
            return state;
        }

        private static WorkshopEntry Item(string id)
        {
            return new WorkshopEntry(WorkshopEntryKind.Item, id);
        }

        private static WorkshopDraft Draft(GameState state, WorkshopEntry entry)
        {
            var draft = new WorkshopDraft();
            draft.Start(state, entry);
            return draft;
        }

        private static WorkshopDetails Details(GameState state, WorkshopEntry entry)
        {
            return WorkshopDetailsBuilder.Build(state, Draft(state, entry));
        }

        // ---------- listy ----------

        [Test]
        public void Make_ReadyThenMissingOne_RestBehindButton()
        {
            GameState state = DayState("wire", "hook");
            List<WorkshopSection> sections = WorkshopRows.Sections(state, WorkshopTab.Make, Item("rope"), false);
            Assert.AreEqual("rope", sections[0].Rows.Single().Entry.Id);
            Assert.IsTrue(sections[0].Rows[0].Selected);
            Assert.AreEqual(WorkshopCatalog.MissingShown, sections[1].Rows.Count);

            int shown = sections.Sum(section => section.Rows.Count);
            Assert.AreEqual(state.Content.Equipment.Count, shown + WorkshopRows.HiddenCount(state));
            Assert.AreEqual(state.Content.Equipment.Count,
                WorkshopRows.Sections(state, WorkshopTab.Make, Item("rope"), true).Sum(section => section.Rows.Count), "po rozwinięciu widać wszystko");
        }

        [Test]
        public void Repair_UsedItemsFirst_WithUses()
        {
            GameState state = DayState();
            TestHelpers.AddItem(state, "rope");
            TestHelpers.AddUsedItem(state, 1, "decoy", "strap");
            WorkshopRow row = WorkshopRows.Sections(state, WorkshopTab.Repair, default, false).Single().Rows[0];
            Assert.AreEqual(("Wabik + Pasek", 1, 2), (row.Name, row.Uses, row.MaxUses));
            StringAssert.Contains("zużyty raz", row.Note);
        }

        [Test]
        public void Schematics_PartsFirst()
        {
            GameState state = DayState();
            state.Schematics.Add(new Schematic(SchematicKind.Item, "rope"));
            state.Schematics.Add(new Schematic(SchematicKind.Part, "spring"));
            CollectionAssert.AreEqual(new[] { "spring", "rope" }, WorkshopCatalog.Schematics(state).Select(entry => entry.Id));
        }

        [Test]
        public void EmptyTabs_HaveNoFirstRow_ButExplain()
        {
            GameState state = DayState();
            foreach (WorkshopTab tab in new[] { WorkshopTab.Repair, WorkshopTab.Schematics })
            {
                Assert.IsNull(WorkshopCatalog.First(state, tab));
                Assert.IsNotEmpty(WorkshopDetailsBuilder.Empty(tab).Description);
            }
        }

        [Test]
        public void Default_OrderThenReadyThenMissing()
        {
            GameState state = DayState();
            Assert.AreEqual(WorkshopEntryKind.Item, WorkshopCatalog.Default(state).Kind);
            foreach (string part in new[] { "wire", "hook", "bulb" })
                state.Parts.Add(part);
            Assert.AreEqual("lantern", WorkshopCatalog.Default(state).Id);
            state.WorkshopOrder = new WorkshopOrder("rope");
            Assert.AreEqual("rope", WorkshopCatalog.Default(state).Id);
            EquipmentItem used = TestHelpers.AddUsedItem(state, 1, "rope");
            state.WorkshopOrder = WorkshopOrder.ForRepair(used.Id, "wire");
            Assert.AreEqual(used.Id, WorkshopCatalog.Default(state).ItemId);
            state.Equipment.Remove(used.Id);
            Assert.AreEqual("lantern", WorkshopCatalog.Default(state).Id, "naprawianej sztuki już nie ma");
        }

        // ---------- szkic ----------

        [Test]
        public void Draft_TogglesFittingUpgrade_RefusesOther()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap", "plate");
            WorkshopDraft draft = Draft(state, Item("rope"));
            Assert.AreEqual(WorkshopBlockReason.UpgradeDoesNotFit, draft.ToggleUpgrade(state, "plate"));
            Assert.AreEqual(WorkshopBlockReason.None, draft.ToggleUpgrade(state, "cloth"));
            Assert.AreEqual(WorkshopBlockReason.NoFreeSlot, draft.ToggleUpgrade(state, "strap"));
            Assert.AreEqual(WorkshopBlockReason.None, draft.ToggleUpgrade(state, "cloth"), "drugie kliknięcie zdejmuje");
            Assert.AreEqual(0, draft.Upgrades.Count);
        }

        [Test]
        public void Draft_TwoUpgrades_CrafterBecomesHandyman()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap");
            TestHelpers.SetTrait(state, 3, "handyman");
            WorkshopDraft draft = Draft(state, Item("rope"));
            draft.ChooseCrafter(1);
            Assert.AreEqual(1, draft.Crafter(state));
            draft.ToggleUpgrade(state, "cloth");
            draft.ToggleUpgrade(state, "strap");
            Assert.AreEqual(3, draft.Crafter(state), "dwa ulepszenia zrobi tylko Majsterkowicz");
        }

        [Test]
        public void Draft_TodaysOrder_ComesBack()
        {
            GameState state = DayState("wire", "hook", "cloth");
            new SetWorkshopOrderCommand(WorkshopRules.CreateOrder(state.Content, "rope", new[] { "cloth" }), 2).Execute(state);
            WorkshopDraft draft = Draft(state, WorkshopCatalog.Default(state));
            CollectionAssert.AreEqual(new[] { "cloth" }, draft.Upgrades);
            Assert.AreEqual(2, draft.Crafter(state));
            WorkshopDetails details = WorkshopDetailsBuilder.Build(state, draft);
            Assert.IsFalse(details.CanClick);
            StringAssert.Contains("Wybrane na dziś", details.Button);
        }

        [Test]
        public void Draft_Wire_SwitchesReturnedPart()
        {
            GameState state = DayState("bulb", "glass", "wire");
            WorkshopDraft draft = Draft(state, Item("lamp"));
            draft.ToggleUpgrade(state, "wire");
            Assert.AreEqual("bulb", draft.ToOrder(state).ReturnPartId);
            draft.SwitchReturnPart(state);
            Assert.AreEqual("glass", draft.ToOrder(state).ReturnPartId);
        }

        [Test]
        public void Draft_PartsGone_UpgradesDropped()
        {
            GameState state = DayState("wire", "hook", "cloth");
            WorkshopDraft draft = Draft(state, Item("rope"));
            draft.ToggleUpgrade(state, "cloth");
            state.Parts.Remove("cloth");
            draft.DropMissing(state);
            Assert.AreEqual(0, draft.Upgrades.Count);
        }

        [Test]
        public void Draft_Repair_TakesOwnedPart()
        {
            GameState state = DayState("hook");
            EquipmentItem rope = TestHelpers.AddUsedItem(state, 1, "rope");
            WorkshopDraft draft = Draft(state, new WorkshopEntry(WorkshopEntryKind.Repair, "rope", rope.Id));
            Assert.AreEqual("hook", draft.ToOrder(state).RepairPartId);
            state.Parts.Add("wire");
            draft.ChooseRepairPart("wire");
            Assert.AreEqual("wire", draft.ToOrder(state).RepairPartId);
        }

        // ---------- prawy panel ----------

        [Test]
        public void Details_Ready_ShowsRecipeUpgradesPeopleAndButton()
        {
            GameState state = DayState("wire", "hook", "cloth");
            WorkshopDetails details = Details(state, Item("rope"));
            Assert.AreEqual(3, details.Recipe.Count);
            Assert.IsTrue(details.Recipe.All(box => box.Owned));
            CollectionAssert.AreEqual(new[] { true, false, false }, details.Upgrades.Select(tile => tile.Enabled));
            Assert.AreEqual(state.Residents.Count, details.Crafters.Count);
            Assert.AreEqual(1, details.Crafters.Count(tile => tile.Selected));
            Assert.IsTrue(details.CanClick);
            StringAssert.Contains("Lina", details.Button);
            Assert.IsEmpty(details.SourceText);
        }

        [Test]
        public void Details_Plate_AddsUse()
        {
            GameState state = DayState("bulb", "wire", "plate");
            WorkshopDraft draft = Draft(state, Item("lantern"));
            StringAssert.Contains("2 użycia", WorkshopDetailsBuilder.Build(state, draft).Badge);
            draft.ToggleUpgrade(state, "plate");
            StringAssert.Contains("3 użycia", WorkshopDetailsBuilder.Build(state, draft).Badge);
        }

        [Test]
        public void Details_BusyPerson_CannotBeChosen()
        {
            GameState state = DayState("wire", "hook");
            TestHelpers.Assign(state, 0, "farm");
            TileContent busy = Details(state, Item("rope")).Crafters[0];
            Assert.IsFalse(busy.Enabled);
            StringAssert.Contains("pracę", busy.Note);
        }

        // Skąd wziąć część: tylko z tego, co gracz wie.
        [Test]
        public void Details_Missing_SaysWhereToGetPart()
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth(loot: ResourceType.Parts, lootAmount: 2));
            state.Phase = Phase.Day;
            state.Parts.Add("wire");
            state.PartKinds.Clear();
            StringAssert.Contains("nie leży nigdzie", Details(state, Item("rope")).SourceText);
            state.PartKinds.Add("hook");
            WorkshopDetails unknown = Details(state, Item("rope"));
            StringAssert.Contains("nie znasz", unknown.SourceText);
            Assert.IsNull(unknown.SourceSectorId);
            Assert.IsFalse(unknown.CanClick);

            Sector sector = state.Labyrinth.Get(TestHelpers.Near);
            sector.SetParts(new List<string> { "hook", "bulb" });
            Assert.IsNull(Details(state, Item("rope")).SourceSectorId, "strefa nieznana");
            sector.State = SectorState.Mapped;
            Assert.AreEqual(sector.Id, Details(state, Item("rope")).SourceSectorId);

            state.Schematics.Add(new Schematic(SchematicKind.Part, "hook"));
            StringAssert.Contains("schemat", Details(state, Item("rope")).SourceText);
        }

        [Test]
        public void Details_Repair_EitherPart_OrSource()
        {
            GameState state = DayState();
            EquipmentItem rope = TestHelpers.AddUsedItem(state, 1, "rope");
            var entry = new WorkshopEntry(WorkshopEntryKind.Repair, "rope", rope.Id);
            Assert.IsFalse(Details(state, entry).CanClick);
            Assert.IsNotEmpty(Details(state, entry).SourceText);
            state.Parts.Add("hook");
            WorkshopDetails details = Details(state, entry);
            Assert.IsTrue(details.CanClick);
            CollectionAssert.AreEqual(new[] { false, true }, details.Recipe.Select(box => box.Selected));

            EquipmentItem fresh = TestHelpers.AddItem(state, "rope");
            Assert.IsFalse(Details(state, new WorkshopEntry(WorkshopEntryKind.Repair, "rope", fresh.Id)).CanClick);
        }

        [Test]
        public void Details_PartSchematic_SaysWhatItCompletes()
        {
            GameState state = DayState("strap");
            state.Schematics.Add(new Schematic(SchematicKind.Part, "spring"));
            WorkshopDetails details = Details(state, new WorkshopEntry(WorkshopEntryKind.PartSchematic, "spring"));
            Assert.AreEqual("crossbow", details.Useful.Single().Key);
            Assert.IsTrue(details.CanClick);
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount);
            details = Details(state, new WorkshopEntry(WorkshopEntryKind.PartSchematic, "spring"));
            Assert.IsFalse(details.CanClick);
            StringAssert.Contains(UiWorkshopText.PartCost(state), details.Button);
        }

        [Test]
        public void Details_EveryRowInEveryPhase_CanBeShown([Values] Phase phase)
        {
            GameState state = DayState("wire", "hook");
            state.Phase = phase;
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                WorkshopDetails details = Details(state, Item(item.Id));
                Assert.IsNotEmpty(details.Effect, item.Id);
                Assert.IsNotEmpty(details.Button, item.Id);
                Assert.IsNotEmpty(UiWorkshopText.Purpose(state.Content, item), item.Id);
                if (phase != Phase.Day)
                    Assert.IsFalse(details.CanClick, item.Id);
            }
        }

        // ---------- strona części ----------

        [Test]
        public void PartPage_ListsRecipesAndUpgradesWithNotes()
        {
            GameState state = DayState("strap", "cloth");
            PartPage page = WorkshopRows.Part(state, "strap");
            CollectionAssert.AreEquivalent(new[] { "crossbow", "pads", "backpack" }, page.MakesTiles.Select(line => line.Key));
            StringAssert.Contains("możesz zrobić", page.MakesTiles.First(line => line.Key == "backpack").Note);
            Assert.AreEqual("czołówka", page.UpgradesTiles.First(line => line.Key == "lantern").Note);
        }

        [Test]
        public void Prototype_EveryUpgradeHasNoteAndShortText()
        {
            GameContent content = GameContent.CreatePrototype();
            foreach (EquipmentDefinition item in content.Equipment)
            {
                foreach (string part in item.UpgradePartIds)
                    Assert.IsNotEmpty(item.UpgradeNote(part), $"{item.Id} + {part}");
            }
            foreach (PartDefinition part in content.Parts)
                Assert.IsNotEmpty(UiWorkshopText.UpgradeShort(content, part), part.Id);
        }

        [Test]
        public void OrderLine_NamesRepairAndPart()
        {
            GameState state = DayState();
            state.WorkshopOrder = WorkshopOrder.ForPart("spring");
            StringAssert.Contains("Sprężyna", UiWorkshopText.OrderLine(state));
            state.WorkshopOrder = WorkshopOrder.ForRepair(TestHelpers.AddUsedItem(state, 1, "rope").Id, "wire");
            StringAssert.Contains("naprawa", UiWorkshopText.OrderLine(state));
        }

        // ---------- ikony ----------

        [Test]
        public void Icons_EveryPartItemAndSchematicHasOne()
        {
            GameContent content = GameContent.CreatePrototype();
            var ids = content.Parts.Select(p => p.Id).Concat(content.Equipment.Select(e => e.Id)).Append(UiItemIcons.Schematic).Append("build");
            foreach (string id in ids)
                Assert.IsNotNull(UiItemIcons.Get(id), id);
        }
    }
}
