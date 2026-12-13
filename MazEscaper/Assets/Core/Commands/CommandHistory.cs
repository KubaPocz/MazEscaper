using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: pamięta wykonane komendy możliwe do cofnięcia i cofa je od ostatniej.
    /// Wejście: komendy dodawane przez kontroler po ich wykonaniu (historia sama ich nie wykonuje).
    /// Zmienia: stan gry tylko przez Remove (woła Undo komendy); Clear nie dotyka stanu.
    /// Używane przez: GameController.
    /// </summary>
    public class CommandHistory
    {
        private readonly Stack<IUndoableCommand> commands = new Stack<IUndoableCommand>();

        public bool CanUndo
        {
            get { return commands.Count > 0; }
        }

        public void Add(IUndoableCommand command)
        {
            commands.Push(command);
        }

        // Zmienia stan: cofa ostatnio dodaną komendę. Pusty stos rzuca InvalidOperationException.
        public void Remove(GameState state)
        {
            if (!CanUndo)
            {
                throw new InvalidOperationException("Command stack is empty");
            }

            IUndoableCommand command = commands.Pop();
            command.Undo(state);
        }

        // Nie zmienia stanu gry: tylko zapomina historię (np. po zmianie fazy).
        public void Clear()
        {
            commands.Clear();
        }
    }
}