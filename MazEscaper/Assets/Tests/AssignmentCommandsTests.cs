using System;
using NUnit.Framework;
using Core;

namespace Tests
{
    // Komendy kości (prototyp 2.0, Etap 2): połóż, zdejmij (z cofaniem), przerzut (bez cofania).
    public class AssignmentCommandsTests
    {
        private static GameState DayState()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            return state;
        }

        [Test]
        public void AssignDie_ExecutePutsThatDie_UndoFreesIt()
        {
            var state = DayState();
            var command = new AssignDieCommand(0, 2, "farm");

            command.Execute(state);
            Assert.AreEqual("farm", state.Assignments.TargetOf(0, 2));
            Assert.AreEqual(1, state.Assignments.DiceCount(0, "farm"));

            command.Undo(state);
            Assert.IsNull(state.Assignments.TargetOf(0, 2));
        }

        [Test]
        public void MoveDie_MovesThatDie_UndoPutsItBack()
        {
            var state = DayState();
            new AssignDieCommand(0, 1, "farm").Execute(state);
            var move = new MoveDieCommand(0, 1, "well");

            move.Execute(state);
            Assert.AreEqual("well", state.Assignments.TargetOf(0, 1));
            Assert.AreEqual(0, state.Assignments.DiceCount(0, "farm"));

            move.Undo(state);
            Assert.AreEqual("farm", state.Assignments.TargetOf(0, 1));
            Assert.AreEqual(0, state.Assignments.DiceCount(0, "well"));
        }

        [Test]
        public void MoveDie_SameTargetOrFreeDie_NotAllowed()
        {
            var state = DayState();
            new AssignDieCommand(0, 1, "farm").Execute(state);

            Assert.AreEqual(AssignBlockReason.DieAlreadyAssigned, AssignmentRules.MoveBlockReason(state, 0, 1, "farm"));
            Assert.AreEqual(AssignBlockReason.NoSuchDie, AssignmentRules.MoveBlockReason(state, 0, 0, "well"));
            Assert.Throws<System.InvalidOperationException>(() => new MoveDieCommand(0, 1, "farm").Execute(state));
        }

        [Test]
        public void MoveDie_ToFullPosition_Blocked_CheckLeavesPlanUnchanged()
        {
            var state = DayState();
            PositionDefinition farm = state.Content.FindPosition("farm");
            for (int i = 0; i < farm.DiceLimitPerDay; i++)
                new AssignDieCommand(i / 3, i % 3, "farm").Execute(state);
            int resident = farm.DiceLimitPerDay / 3;
            new AssignDieCommand(resident, 0, "well").Execute(state);

            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.MoveBlockReason(state, resident, 0, "farm"));
            Assert.AreEqual("well", state.Assignments.TargetOf(resident, 0));
            Assert.AreEqual(farm.DiceLimitPerDay, state.Assignments.DiceOn("farm"));
            Assert.IsTrue(AssignmentRules.CanMove(state, 0, 0, "well"), "z pełnej uprawy można zabrać");
        }

        [Test]
        public void UnassignDie_ExecuteFreesDie_UndoPutsItBackOnSameTarget()
        {
            var state = DayState();
            new AssignDieCommand(0, 1, "well").Execute(state);
            var remove = new UnassignDieCommand(0, 1);

            remove.Execute(state);
            Assert.IsNull(state.Assignments.TargetOf(0, 1));

            remove.Undo(state);
            Assert.AreEqual("well", state.Assignments.TargetOf(0, 1));
        }

        [Test]
        public void AssignDie_WhenNotAllowed_Throws()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Evening; // przydział niedozwolony

            Assert.Throws<InvalidOperationException>(() => new AssignDieCommand(0, 0, "farm").Execute(state));
        }

        [Test]
        public void AssignDie_SameDieTwice_Throws()
        {
            var state = DayState();
            new AssignDieCommand(0, 0, "farm").Execute(state);

            Assert.Throws<InvalidOperationException>(() => new AssignDieCommand(0, 0, "well").Execute(state));
            Assert.AreEqual(AssignBlockReason.DieAlreadyAssigned, AssignmentRules.BlockReason(state, 0, 0, "well"));
        }

        [Test]
        public void AssignDie_IndexOutsideRoll_IsNoSuchDie()
        {
            var state = DayState();

            Assert.AreEqual(AssignBlockReason.NoSuchDie, AssignmentRules.BlockReason(state, 0, 3, "farm"));
            Assert.AreEqual(AssignBlockReason.NoSuchDie, AssignmentRules.BlockReason(state, 0, -1, "farm"));
        }

        [Test]
        public void UnassignDie_FreeDie_Throws()
        {
            var state = DayState();

            Assert.Throws<InvalidOperationException>(() => new UnassignDieCommand(0, 0).Execute(state));
        }

        [Test]
        public void UndoInReverseOrder_RestoresPreviousPlan()
        {
            var state = DayState();
            var first = new AssignDieCommand(0, 0, "farm");
            var second = new AssignDieCommand(1, 0, "well");
            first.Execute(state);
            second.Execute(state);

            second.Undo(state);
            first.Undo(state);

            Assert.AreEqual(0, state.Assignments.Entries.Count);
        }

        [Test]
        public void RerollDie_UsesRerollAndChangesOnlyThatDie()
        {
            var state = TestHelpers.MakeState(random: new FakeRandom { NextIntReturnsMax = true });
            state.Phase = Phase.Day;
            state.Dice.Set(0, new[] { 1, 2, 3 }, rerolls: 1);

            new RerollDieCommand(0, 0).Execute(state);

            CollectionAssert.AreEqual(new[] { 6, 2, 3 }, state.Dice.Of(0).Values);
            Assert.AreEqual(0, state.Dice.Of(0).RerollsLeft);
            Assert.Throws<InvalidOperationException>(() => new RerollDieCommand(0, 1).Execute(state), "bez przerzutów");
        }

        [Test]
        public void RerollDie_AssignedDieOrOutsideDay_NotAllowed()
        {
            var state = DayState();
            state.Dice.Set(0, new[] { 1, 2, 3 }, rerolls: 2);
            new AssignDieCommand(0, 0, "farm").Execute(state);

            Assert.IsFalse(DiceRules.CanReroll(state, 0, 0), "kość na stanowisku");
            Assert.IsTrue(DiceRules.CanReroll(state, 0, 1));
            state.Phase = Phase.Evening;
            Assert.IsFalse(DiceRules.CanReroll(state, 0, 1), "tylko w dzień");
        }
    }
}
