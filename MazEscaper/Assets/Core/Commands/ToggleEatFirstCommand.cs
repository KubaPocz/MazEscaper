using System;

namespace Core
{
    /// <summary>
    /// Rola: włącza albo wyłącza "je pierwszy" u mieszkańca (kolejność racji przy niedoborze, GDD 4.5).
    /// Ustawienie zostaje na kolejne dni, dopóki gracz go nie zmieni.
    /// Widok sprawdza wcześniej RationRules.CanToggleEatFirst; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class ToggleEatFirstCommand : IUndoableCommand
    {
        private readonly int residentId;

        public ToggleEatFirstCommand(int residentId)
        {
            this.residentId = residentId;
        }

        public void Execute(GameState state)
        {
            if (!RationRules.CanToggleEatFirst(state, residentId))
                throw new InvalidOperationException("Zmiana kolejnosci racji niedozwolona.");
            Toggle(state);
        }

        public void Undo(GameState state)
        {
            Toggle(state);
        }

        private void Toggle(GameState state)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            resident.EatsFirst = !resident.EatsFirst;
        }
    }
}
