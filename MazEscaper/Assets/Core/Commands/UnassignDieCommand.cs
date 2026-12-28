using System;

namespace Core
{
    /// <summary>
    /// Rola: zdejmuje kość mieszkańca z celu (kość wraca do wolnych). Cofnięcie kładzie ją z powrotem.
    /// </summary>
    public class UnassignDieCommand : IUndoableCommand
    {
        private readonly int residentId;
        private readonly int dieIndex;
        private string targetId;

        public UnassignDieCommand(int residentId, int dieIndex)
        {
            this.residentId = residentId;
            this.dieIndex = dieIndex;
        }

        public void Execute(GameState state)
        {
            if (!AssignmentRules.CanRemove(state, residentId, dieIndex))
                throw new InvalidOperationException("Tej kosci nie mozna zdjac.");
            targetId = state.Assignments.TargetOf(residentId, dieIndex);
            state.Assignments.Remove(residentId, dieIndex);
        }

        public bool CanUndo(GameState state)
        {
            return AssignmentRules.CanAssign(state, residentId, dieIndex, targetId);
        }

        public void Undo(GameState state)
        {
            state.Assignments.Add(residentId, dieIndex, targetId);
        }
    }
}
