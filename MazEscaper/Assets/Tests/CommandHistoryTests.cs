using System;
using Core;
using NUnit.Framework;

namespace Tests
{
    public class CommandHistoryTests
    {
        private const string Farm = "farm";
        private const string Well = "well";

        // Stan w fazie Dzien (przydzial dziala tylko wtedy).
        private static GameState MakeDayState()
        {
            GameState state = TestHelpers.MakeState(80, 80, null);
            new AdvancePhaseCommand().Execute(state);
            return state;
        }

        // Tak jak kontroler: najpierw Execute, potem Add.
        private static void Do(GameState state, CommandHistory history, IUndoableCommand command)
        {
            command.Execute(state);
            history.Add(command);
        }

        [Test]
        public void CanUndo_NewHistory_IsFalse()
        {
            Assert.IsFalse(new CommandHistory().CanUndo);
        }

        [Test]
        public void CanUndo_AfterAdd_IsTrue()
        {
            GameState state = MakeDayState();
            CommandHistory history = new CommandHistory();

            Do(state, history, new AssignDieCommand(state.Residents[0].Id, 0, Farm));

            Assert.IsTrue(history.CanUndo);
        }

        [Test]
        public void Remove_ThreeCommands_UndoesInReverseOrder()
        {
            GameState state = MakeDayState();
            CommandHistory history = new CommandHistory();
            var r0 = state.Residents[0].Id;
            var r1 = state.Residents[1].Id;

            Do(state, history, new AssignDieCommand(r0, 0, Farm));
            Do(state, history, new AssignDieCommand(r0, 1, Well));
            Do(state, history, new AssignDieCommand(r1, 0, Farm));
            Assert.AreEqual(2, state.Assignments.DiceOn(Farm));

            history.Remove(state); // cofa r1 -> farm
            Assert.AreEqual(1, state.Assignments.DiceOn(Farm));
            Assert.AreEqual(0, state.Assignments.DiceUsedBy(r1));

            history.Remove(state); // cofa r0 -> well
            Assert.AreEqual(0, state.Assignments.DiceOn(Well));

            history.Remove(state); // cofa r0 -> farm
            Assert.AreEqual(0, state.Assignments.DiceOn(Farm));
            Assert.IsFalse(history.CanUndo);
        }

        [Test]
        public void Remove_EmptyHistory_Throws()
        {
            GameState state = MakeDayState();
            CommandHistory history = new CommandHistory();

            // Jesli Twoja implementacja rzuca inny typ, zmien go tutaj.
            Assert.Throws<InvalidOperationException>(() => history.Remove(state));
        }

        [Test]
        public void Clear_AfterTwoAdds_EmptiesStackButKeepsPoints()
        {
            GameState state = MakeDayState();
            CommandHistory history = new CommandHistory();
            var r0 = state.Residents[0].Id;

            Do(state, history, new AssignDieCommand(r0, 0, Farm));
            Do(state, history, new AssignDieCommand(r0, 1, Well));

            history.Clear();

            Assert.IsFalse(history.CanUndo);
            Assert.AreEqual(1, state.Assignments.DiceOn(Farm));
            Assert.AreEqual(1, state.Assignments.DiceOn(Well));
        }

        [Test]
        public void Remove_UndoingUnassignDieCommand_RestoresDie()
        {
            GameState state = MakeDayState();
            CommandHistory history = new CommandHistory();
            var r0 = state.Residents[0].Id;

            // Dwie kości na farm bez historii.
            TestHelpers.Assign(state, r0, Farm);
            TestHelpers.Assign(state, r0, Farm);

            Do(state, history, new UnassignDieCommand(r0, 1));
            Assert.AreEqual(1, state.Assignments.DiceOn(Farm));

            history.Remove(state);

            Assert.AreEqual(2, state.Assignments.DiceOn(Farm));
            Assert.AreEqual(1, AssignmentRules.FreeDiceCount(state, r0)); // 3 - 2
        }
    }
}