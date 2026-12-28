using System;

namespace Core
{
    /// <summary>
    /// Rola: kładzie jedną kość mieszkańca na cel (stanowisko, czynność albo odpoczynek).
    /// Widok sprawdza wcześniej AssignmentRules.CanAssign; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class AssignDieCommand : IUndoableCommand
    {
        private readonly int residentId;
        private readonly int dieIndex;
        private readonly string targetId;

        public AssignDieCommand(int residentId, int dieIndex, string targetId)
        {
            this.residentId = residentId;
            this.dieIndex = dieIndex;
            this.targetId = targetId;
        }

        public void Execute(GameState state)
        {
            if (!AssignmentRules.CanAssign(state, residentId, dieIndex, targetId))
                throw new InvalidOperationException("Przydzial kosci niedozwolony: "
                    + AssignmentRules.BlockReason(state, residentId, dieIndex, targetId));
            state.Assignments.Add(residentId, dieIndex, targetId);
        }

        public bool CanUndo(GameState state)
        {
            return state.Assignments.TargetOf(residentId, dieIndex) == targetId;
        }

        public void Undo(GameState state)
        {
            state.Assignments.Remove(residentId, dieIndex);
        }
    }
}
