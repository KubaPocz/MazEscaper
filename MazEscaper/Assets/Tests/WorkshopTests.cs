using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Warsztat (GDD 4.10): jedna osoba przez cały dzień robi wybrany przedmiot z dwóch części i surowca.
    public class WorkshopTests
    {
        private const string Workshop = "workshop";

        private static GameState DayState(params string[] parts)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Storehouse.Stone.AddResource(20);
            foreach (string part in parts)
                state.Parts.Add(part);
            return state;
        }

        private static WorkshopOrder Order(GameState state, string equipmentId, params string[] upgrades)
        {
            return WorkshopRules.CreateOrder(state.Content, equipmentId, upgrades);
        }

        private static void Choose(GameState state, string equipmentId, params string[] upgrades)
        {
            new SetWorkshopOrderCommand(Order(state, equipmentId, upgrades)).Execute(state);
        }

        // ---------- wybór ----------

        [Test]
        public void Column_VisibleOnceSettlementHasAnyPart()
        {
            CollectionAssert.DoesNotContain(AssignmentRules.TargetsToday(DayState()), Workshop);
            CollectionAssert.Contains(AssignmentRules.TargetsToday(DayState("wire")), Workshop);
        }

        [Test]
        public void Order_NeedsBothRecipeParts()
        {
            Assert.AreEqual(WorkshopBlockReason.PartMissing, WorkshopRules.BlockReason(DayState("wire"), new WorkshopOrder("rope")));
            GameState state = DayState("wire", "hook");
            Assert.AreEqual(WorkshopBlockReason.None, WorkshopRules.BlockReason(state, new WorkshopOrder("rope")));
            CollectionAssert.AreEqual(new[] { "bulb" }, WorkshopRules.MissingParts(state, state.Content.FindEquipment("lantern")));
        }

        [Test]
        public void Order_NeedsMaterialAndDay()
        {
            GameState state = DayState("wire", "hook");
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(WorkshopBlockReason.NotEnoughMaterial, WorkshopRules.BlockReason(state, new WorkshopOrder("rope")));
            state.Phase = Phase.Evening;
            Assert.AreEqual(WorkshopBlockReason.NotDayPhase, WorkshopRules.BlockReason(state, new WorkshopOrder("rope")));
        }

        [Test]
        public void Upgrade_BlockReasons()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap", "plate");
            EquipmentDefinition rope = state.Content.FindEquipment("rope");
            var none = new string[0];

            Assert.AreEqual(WorkshopBlockReason.None, WorkshopRules.UpgradeBlockReason(state, rope, none, "cloth"));
            Assert.AreEqual(WorkshopBlockReason.UpgradeDoesNotFit, WorkshopRules.UpgradeBlockReason(state, rope, none, "plate"));
            Assert.AreEqual(WorkshopBlockReason.NoSparePart, WorkshopRules.UpgradeBlockReason(state, rope, none, "spring"));
            Assert.AreEqual(WorkshopBlockReason.UpgradeRepeated, WorkshopRules.UpgradeBlockReason(state, rope, new[] { "cloth" }, "cloth"));
            Assert.AreEqual(WorkshopBlockReason.NoFreeSlot, WorkshopRules.UpgradeBlockReason(state, rope, new[] { "cloth" }, "strap"));
            Assert.AreEqual(WorkshopBlockReason.PartMissing,
                WorkshopRules.UpgradeBlockReason(state, state.Content.FindEquipment("lantern"), none, "strap"));
        }

        [Test]
        public void Select_UndoRestoresPrevious()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap");
            Choose(state, "rope");
            WorkshopOrder first = state.WorkshopOrder;
            var command = new SetWorkshopOrderCommand(Order(state, "backpack"));

            command.Execute(state);
            Assert.AreEqual("backpack", state.WorkshopOrder.EquipmentId);
            command.Undo(state);

            Assert.AreSame(first, state.WorkshopOrder);
            Assert.Throws<System.InvalidOperationException>(() => new SetWorkshopOrderCommand(new WorkshopOrder("sword")).Execute(state));
        }

        [Test]
        public void Order_SameAs_IgnoresUpgradeOrder()
        {
            var order = new WorkshopOrder("rope", new[] { "cloth", "strap" });
            Assert.IsTrue(order.SameAs(new WorkshopOrder("rope", new[] { "strap", "cloth" })));
            Assert.IsFalse(order.SameAs(new WorkshopOrder("rope", new[] { "cloth" })));
            Assert.IsFalse(order.SameAs(null));
        }

        // ---------- dzień w Warsztacie ----------

        [Test]
        public void Die_NeedsOrderFirst_ThenAnyValueWorks()
        {
            GameState state = DayState("wire", "hook");
            TestHelpers.SetDice(state, 1);
            Assert.AreEqual(AssignBlockReason.NoWorkshopOrder, AssignmentRules.BlockReason(state, 0, 0, Workshop));

            Choose(state, "rope");
            Assert.IsTrue(AssignmentRules.CanAssign(state, 0, 0, Workshop));
        }

        [Test]
        public void CraftDay_TakesWholeDay_OnePerson()
        {
            GameState state = DayState("wire", "hook");
            Choose(state, "rope");
            TestHelpers.Assign(state, 1, "farm");
            Assert.AreEqual(AssignBlockReason.HasWork, AssignmentRules.BlockReasonAny(state, 1, Workshop));

            TestHelpers.Assign(state, 0, Workshop);

            Assert.IsTrue(ActivityRules.IsCraftDay(state, 0));
            Assert.AreEqual(AssignBlockReason.CraftDay, AssignmentRules.BlockReasonAny(state, 0, "farm"));
            Assert.AreEqual(AssignBlockReason.CraftDay, AssignmentRules.BlockReasonAny(state, 0, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.BlockReasonAny(state, 2, Workshop));
        }

        [Test]
        public void SecondUpgrade_OnlyHandyman()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap");
            TestHelpers.SetTrait(state, 0, "handyman");
            Choose(state, "rope", "cloth", "strap");

            Assert.AreEqual(AssignBlockReason.NeedsCraftsman, AssignmentRules.BlockReasonAny(state, 1, Workshop));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, Workshop));
        }

        [Test]
        public void Evening_MakesItem_TakesPartsAndMaterialOnce()
        {
            GameState state = DayState("wire", "wire", "hook", "cloth");
            int wood = state.Storehouse.Wood.CurrentAmount;
            Choose(state, "rope", "cloth");
            Assert.AreEqual(0, ActionRules.CostToday(state, ResourceType.Wood), "nikt jeszcze nad tym nie pracuje");
            TestHelpers.Assign(state, 0, Workshop);
            Assert.AreEqual(6, ActionRules.CostToday(state, ResourceType.Wood));

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Equipment.Count("rope"));
            Assert.AreEqual(wood - 6, state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(1, state.Parts.Total);
            Assert.AreEqual(1, state.Parts.Count("wire"));
            Assert.IsTrue(state.CraftedItem.HasUpgrade("cloth"));
            Assert.IsNull(state.WorkshopOrder);
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);
            Assert.IsNull(state.CraftedItem, "nastepny wieczor bez pracy w Warsztacie");
        }

        [Test]
        public void Evening_OrderWithoutPerson_Waits()
        {
            GameState state = DayState("wire", "hook");
            Choose(state, "rope");
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(0, state.Equipment.All.Count);
            Assert.AreEqual(2, state.Parts.Total);
            Assert.AreEqual("rope", state.WorkshopOrder.EquipmentId);
        }

        [Test]
        public void CraftDay_RemovesFatigue_NotAWorkDay()
        {
            GameState state = DayState("wire", "hook");
            Choose(state, "rope");
            Resident crafter = state.Residents[0];
            StatusSystem.Grant(state, crafter, state.Content.FindStatus(StatusIds.Fatigue), false);
            int streak = crafter.ConsecutiveWorkDays;
            TestHelpers.Assign(state, 0, Workshop);
            Assert.IsTrue(ActivityRules.ForecastTonight(state, crafter).Any(f => f.Removes && f.Status.Id == StatusIds.Fatigue));

            PhaseSystem.NextPhase(state);

            Assert.IsFalse(StatusRules.Has(crafter, StatusIds.Fatigue));
            Assert.IsFalse(StatusRules.Has(crafter, StatusIds.Rested));
            Assert.AreEqual(streak, crafter.ConsecutiveWorkDays);
        }

        [Test]
        public void Order_SurvivesSaveAndLoad()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3));
            state.Phase = Phase.Day;
            state.Storehouse.Stone.AddResource(20);
            foreach (string part in new[] { "bulb", "glass", "wire" })
                state.Parts.Add(part);
            Choose(state, "lamp", "wire");
            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.IsTrue(state.WorkshopOrder.SameAs(loaded.WorkshopOrder));
            Assert.AreEqual("bulb", loaded.WorkshopOrder.ReturnPartId, "Drut oddaje domyslnie pierwsza czesc");
            Assert.AreEqual(3, loaded.Parts.Total);
            CollectionAssert.AreEqual(state.PartKinds, loaded.PartKinds);

            state.WorkshopOrder = WorkshopOrder.ForRepair(7, "hook");
            loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            Assert.IsTrue(state.WorkshopOrder.SameAs(loaded.WorkshopOrder), "naprawa");
        }

        // ---------- naprawa ----------

        [Test]
        public void Repair_OnlyUsedItem_WithRecipePart()
        {
            GameState state = DayState("wire", "cloth");
            EquipmentItem fresh = TestHelpers.AddItem(state, "rope");
            EquipmentItem used = TestHelpers.AddUsedItem(state, 1, "rope", "plate");
            Assert.AreEqual(WorkshopBlockReason.RepairNotNeeded, WorkshopRules.BlockReason(state, WorkshopOrder.ForRepair(fresh.Id, "wire")));
            Assert.AreEqual(WorkshopBlockReason.WrongRepairPart, WorkshopRules.BlockReason(state, WorkshopOrder.ForRepair(used.Id, "cloth")));
            Assert.AreEqual(WorkshopBlockReason.PartMissing, WorkshopRules.BlockReason(state, WorkshopOrder.ForRepair(used.Id, "hook")));
            Assert.AreEqual(WorkshopBlockReason.UnknownItem, WorkshopRules.BlockReason(state, WorkshopOrder.ForRepair(99, "wire")));
            Assert.AreEqual(WorkshopBlockReason.None, WorkshopRules.BlockReason(state, WorkshopOrder.ForRepair(used.Id, "wire")));
        }

        [Test]
        public void Repair_Evening_RestoresAllUses_TakesOnlyPart()
        {
            GameState state = DayState("wire", "hook");
            int wood = state.Storehouse.Wood.CurrentAmount;
            EquipmentItem rope = TestHelpers.AddUsedItem(state, 1, "rope", "plate");
            new SetWorkshopOrderCommand(WorkshopOrder.ForRepair(rope.Id, "wire"), 0).Execute(state);

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(3, rope.UsesLeft);
            Assert.AreEqual(rope.Id, state.RepairedItemId);
            Assert.AreEqual(1, state.Parts.Total);
            Assert.AreEqual(wood, state.Storehouse.Wood.CurrentAmount);
            Assert.IsNull(state.WorkshopOrder);
        }

        // ---------- wybór razem z osobą ----------

        [Test]
        public void OrderWithCrafter_ReplacesOrderAndPerson_UndoRestoresBoth()
        {
            GameState state = DayState("wire", "hook", "bulb");
            new SetWorkshopOrderCommand(Order(state, "rope"), 0).Execute(state);
            Assert.AreEqual(0, WorkshopRules.Crafter(state).Id);

            var change = new SetWorkshopOrderCommand(Order(state, "lantern"), 1);
            change.Execute(state);
            Assert.AreEqual((1, "lantern"), (WorkshopRules.Crafter(state).Id, state.WorkshopOrder.EquipmentId));
            Assert.AreEqual(0, state.Assignments.DiceUsedBy(0), "poprzednia osoba odzyskuje kosc");

            change.Undo(state);
            Assert.AreEqual((0, "rope"), (WorkshopRules.Crafter(state).Id, state.WorkshopOrder.EquipmentId));
            Assert.AreEqual(0, state.Assignments.DiceUsedBy(1));
        }

        [Test]
        public void CrafterBlockReason_ChecksPerson_LeavesPlanAlone()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap");
            TestHelpers.SetTrait(state, 0, "handyman");
            TestHelpers.Assign(state, 2, "farm");
            WorkshopOrder rich = Order(state, "rope", "cloth", "strap");
            Assert.AreEqual(AssignBlockReason.None, WorkshopRules.CrafterBlockReason(state, rich, 0));
            Assert.AreEqual(AssignBlockReason.NeedsCraftsman, WorkshopRules.CrafterBlockReason(state, rich, 1));
            Assert.AreEqual(AssignBlockReason.HasWork, WorkshopRules.CrafterBlockReason(state, rich, 2));
            Assert.IsNull(state.WorkshopOrder);

            new SetWorkshopOrderCommand(Order(state, "rope"), 0).Execute(state);
            Assert.AreEqual(AssignBlockReason.None, WorkshopRules.CrafterBlockReason(state, state.WorkshopOrder, 1), "mozna zmienic osobe");
            Assert.AreEqual(0, WorkshopRules.Crafter(state).Id);
            Assert.Throws<System.InvalidOperationException>(() => new SetWorkshopOrderCommand(state.WorkshopOrder, 2).Execute(state));
        }
    }
}
