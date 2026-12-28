using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: pamięta wykonane komendy możliwe do cofnięcia i cofa je od ostatniej.
    /// Komendy, których nie da się już cofnąć (CanUndo), pomija.
    /// Wejście: komendy dodawane przez kontroler po ich wykonaniu (historia sama ich nie wykonuje).
    /// Zmienia: stan gry tylko przez Remove (woła Undo komendy); Clear nie dotyka stanu.
    /// Używane przez: GameController.
    /// </summary>
    public class CommandHistory
    {
        private readonly Stack<IUndoableCommand> commands = new Stack<IUndoableCommand>();

        public bool CanUndo(GameState state)
        {
            foreach (IUndoableCommand command in commands)
            {
                if (command.CanUndo(state))
                    return true;
            }
            return false;
        }

        public void Add(IUndoableCommand command)
        {
            commands.Push(command);
        }

        // Zmienia stan: cofa ostatnią komendę, którą da się cofnąć, i zapomina nowsze. Gdy takiej nie ma, rzuca InvalidOperationException.
        public void Remove(GameState state)
        {
            if (!CanUndo(state))
                throw new InvalidOperationException("Nie ma czego cofnac.");

            IUndoableCommand command = commands.Pop();
            while (!command.CanUndo(state))
                command = commands.Pop();
            command.Undo(state);
        }

        // Nie zmienia stanu gry: tylko zapomina historię (np. po zmianie fazy).
        public void Clear()
        {
            commands.Clear();
        }
    }
}