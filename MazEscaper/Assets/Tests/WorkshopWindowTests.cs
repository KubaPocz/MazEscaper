using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Okno Warsztatu (GDD 4.10): co leży w zakładkach, szkic zlecenia, opisy i ikony.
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

        private static WorkshopDraft Draft(GameState state, string itemId)
        {
            var draft = new WorkshopDraft();
            draft.Start(state, itemId);
            return draft;
        }

        // ---------- zakładki ----------

        [Test]
        public void Parts_ShowsOnlyOwnedKinds()
        {
            GameState state = DayState("wire", "wire", "hook");
            CollectionAssert.AreEqual(new[] { "wire", "hook" }, WorkshopCatalog.Parts(state).Select(e => e.Id));
            Assert.AreEqual(2, UiWorkshopText.EntryCount(state, WorkshopCatalog.Parts(state)[0]));
        }

        [Test]
        public void Items_SplitByRecipe_EveryItemInOneSection()
        {
            GameState state = DayState("wire", "hook");
            CollectionAssert.AreEqual(new[] { "rope" }, WorkshopCatalog.Items(state, true).Select(e => e.Id));
            Assert.AreEqual(state.Content.Equipment.Count - 1, WorkshopCatalog.Items(state, false).Count);
        }

        [Test]
        public void Schematics_PartsFirst_NamedAndWithoutCount()
        {
            GameState state = DayState();
            Assert.IsEmpty(WorkshopCatalog.Schematics(state));
            state.Schematics.Add(new Schematic(SchematicKind.Item, "rope"));
            state.Schematics.Add(new Schematic(SchematicKind.Part, "spring"));
            var entries = WorkshopCatalog.Schematics(state);
            CollectionAssert.AreEqual(new[] { "Schemat: Sprezyna", "Schemat: Lina" },
                entries.Select(e => UiWorkshopText.EntryName(state.Content, e)));
            Assert.IsTrue(entries.All(e => e.IsSchematic && UiWorkshopText.EntryCount(state, e) == 0));
        }

        [Test]
        public void Default_OrderThenCraftableThenFirstItem()
        {
            GameState state = DayState();
            Assert.AreEqual(state.Content.Equipment[0].Id, WorkshopCatalog.Default(state).Id);
            state.Parts.Add("wire");
            state.Parts.Add("hook");
            Assert.AreEqual(new WorkshopEntry(WorkshopEntryKind.Item, "rope"), WorkshopCatalog.Default(state));
            state.WorkshopOrder = WorkshopOrder.ForPart("spring");
            Assert.AreEqual(new WorkshopEntry(WorkshopEntryKind.PartSchematic, "spring"), WorkshopCatalog.Default(state));
        }

        // ---------- szkic zlecenia ----------

        [Test]
        public void Draft_AddsFittingPart_RefusesOther()
        {
            GameState state = DayState("wire", "hook", "cloth", "bulb");
            WorkshopDraft draft = Draft(state, "rope");
            Assert.AreEqual(WorkshopBlockReason.UpgradeDoesNotFit, draft.TryAdd(state, "bulb"));
            Assert.AreEqual(WorkshopBlockReason.None, draft.TryAdd(state, "cloth"));
            Assert.AreEqual(0, draft.Spare(state, "cloth"));
            CollectionAssert.AreEqual(new[] { "cloth" }, draft.ToOrder(state).UpgradePartIds);
            draft.RemoveAt(0);
            Assert.IsEmpty(draft.Upgrades);
        }

        [Test]
        public void Draft_KnownSchematicAddsSlot()
        {
            GameState state = DayState("wire", "hook");
            int before = Draft(state, "rope").SlotCount(state);
            state.Schematics.Add(new Schematic(SchematicKind.Item, "rope"));
            Assert.AreEqual(before + 1, Draft(state, "rope").SlotCount(state));
            StringAssert.Contains("ze schematu", UiWorkshopText.UpgradesTitle(state, state.Content.FindEquipment("rope")));
        }

        [Test]
        public void Draft_MissingRecipe_NoSlots()
        {
            GameState state = DayState("wire");
            Assert.AreEqual(0, Draft(state, "rope").SlotCount(state));
        }

        [Test]
        public void Draft_TodaysOrder_ComesBackWithUpgrades()
        {
            GameState state = DayState("bulb", "glass", "wire");
            state.WorkshopOrder = new WorkshopOrder("lamp", new[] { "wire" }, "glass");
            Assert.IsTrue(Draft(state, "lamp").ToOrder(state).SameAs(state.WorkshopOrder));
            Assert.IsEmpty(Draft(state, "lantern").Upgrades);
        }

        [Test]
        public void Draft_Wire_SwitchesReturnedPart()
        {
            GameState state = DayState("bulb", "glass", "wire");
            WorkshopDraft draft = Draft(state, "lamp");
            Assert.IsNull(draft.ToOrder(state).ReturnPartId);
            draft.TryAdd(state, "wire");
            Assert.AreEqual("bulb", draft.ToOrder(state).ReturnPartId);
            draft.SwitchReturnPart(state);
            Assert.AreEqual("glass", draft.ToOrder(state).ReturnPartId);
        }

        [Test]
        public void Draft_PartsGone_UpgradesDropped()
        {
            GameState state = DayState("wire", "hook", "cloth");
            WorkshopDraft draft = Draft(state, "rope");
            draft.TryAdd(state, "cloth");
            state.Parts.Remove("cloth");
            draft.DropMissing(state);
            Assert.IsEmpty(draft.Upgrades);
        }

        // ---------- opisy ----------

        [Test]
        public void Details_EveryItemAndPartDescribed()
        {
            GameState state = DayState();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                Assert.IsNotEmpty(item.Description, item.Id);
                string text = UiWorkshopText.ItemDetails(state, item, new string[0]);
                StringAssert.Contains(item.Description, text);
                StringAssert.Contains(UiWorkshopText.ItemEffect(state.Content, item), text);
                StringAssert.Contains("BRAKUJE", text);
            }
            foreach (PartDefinition part in state.Content.Parts)
            {
                Assert.IsNotEmpty(part.Description, part.Id);
                StringAssert.Contains(part.Description, UiWorkshopText.PartDetails(state, part));
            }
        }

        [Test]
        public void Details_Part_ListsRecipesAndUpgradedItems()
        {
            GameState state = DayState("hook");
            string text = UiWorkshopText.PartDetails(state, state.Content.FindPart("hook"));
            StringAssert.Contains("Lina, Lom, Rozporka, Hamak", text);
            StringAssert.Contains("Kusza, Ochraniacze, Plecak", text);
        }

        [Test]
        public void Details_Plate_AddsUse()
        {
            GameState state = DayState("bulb", "wire", "plate");
            EquipmentDefinition item = state.Content.FindEquipment("lantern");
            StringAssert.Contains(UiWorkshopText.Uses(2), UiWorkshopText.ItemDetails(state, item, new[] { "plate" }));
        }

        // Okno można otworzyć zawsze: w każdej fazie i bez części jest co pokazać, tylko zlecenie czeka na dzień.
        [TestCase(Phase.Morning)]
        [TestCase(Phase.Day)]
        [TestCase(Phase.Evening)]
        public void EveryPhase_WindowHasContent_OrderOnlyByDay(Phase phase)
        {
            GameState state = DayState("wire", "hook");
            state.Phase = phase;
            Assert.AreEqual("rope", WorkshopCatalog.Default(state).Id);
            WorkshopOrder order = Draft(state, "rope").ToOrder(state);
            WorkshopBlockReason reason = WorkshopRules.BlockReason(state, order);
            Assert.AreEqual(phase == Phase.Day, reason == WorkshopBlockReason.None);
            Assert.AreEqual(phase == Phase.Day, UiWorkshopText.BlockReasonText(state, order, null, reason).Length == 0);
        }

        [Test]
        public void Details_Item_ListsReadyPiecesWithUpgrades()
        {
            GameState state = DayState();
            EquipmentDefinition rope = state.Content.FindEquipment("rope");
            StringAssert.DoesNotContain("GOTOWE", UiWorkshopText.ItemDetails(state, rope, new string[0]));
            state.Equipment.Create(rope, new[] { state.Content.FindPart("cloth") });
            StringAssert.Contains("Lina + Plotno (uzycia 1)", UiWorkshopText.ItemDetails(state, rope, new string[0]));
        }

        [Test]
        public void PartOrder_TextsNameThePart()
        {
            GameState state = DayState();
            WorkshopOrder order = WorkshopOrder.ForPart("spring");
            StringAssert.Contains("Sprezyna", UiWorkshopText.OrderButton(state, order, false));
            StringAssert.Contains(UiWorkshopText.PartCost(state),
                UiWorkshopText.BlockReasonText(state, order, null, WorkshopBlockReason.NotEnoughMaterial));
            StringAssert.Contains(UiWorkshopText.PartCost(state), UiWorkshopText.PartSchematicDetails(state, state.Content.FindPart("spring")));
        }

        // ---------- ikony ----------

        [Test]
        public void Icons_EveryPartItemAndSchematicHasOne()
        {
            GameContent content = GameContent.CreatePrototype();
            var ids = content.Parts.Select(p => p.Id).Concat(content.Equipment.Select(e => e.Id)).Append(UiItemIcons.Schematic);
            foreach (string id in ids)
                Assert.IsNotNull(UiItemIcons.Get(id), id);
        }
    }
}
