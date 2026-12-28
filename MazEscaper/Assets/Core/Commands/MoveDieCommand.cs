using System;

namespace Core
{
    /// <summary>
    /// Rola: przenosi położoną kość mieszkańca z jednego celu na inny jednym krokiem (jedno Cofnij).
    /// Widok sprawdza wcześniej AssignmentRules.CanMove; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class MoveDieCommand : IUndoableCommand
    {
        private readonly int residentId;
        private readonly int dieIndex;
        private readonly string targetId;
        private string fromTargetId;

        public MoveDieCommand(int residentId, int dieIndex, string targetId)
        {
            this.residentId = residentId;
            this.dieIndex = dieIndex;
            this.targetId = targetId;
        }

        public void Execute(GameState state)
        {
            AssignBlockReason reason = AssignmentRules.MoveBlockReason(state, residentId, dieIndex, targetId);
            if (reason != AssignBlockReason.None)
                throw new InvalidOperationException("Przeniesienie kosci niedozwolone: " + reason);
            fromTargetId = state.Assignments.TargetOf(residentId, dieIndex);
            state.Assignments.Remove(residentId, dieIndex);
            state.Assignments.Add(residentId, dieIndex, targetId);
        }

        public bool CanUndo(GameState state)
        {
            return state.Assignments.TargetOf(residentId, dieIndex) == targetId
                && AssignmentRules.CanMove(state, residentId, dieIndex, fromTargetId);
        }

        public void Undo(GameState state)
        {
            state.Assignments.Remove(residentId, dieIndex);
            state.Assignments.Add(residentId, dieIndex, fromTargetId);
        }
    }
}
