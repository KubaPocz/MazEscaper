using System;

namespace Core
{
    /// <summary>
    /// Rola: zaznacza albo odznacza "Je" u mieszkańca przy niedoborze (GDD 4.5): zaznaczeni dostają
    /// pełną dawkę przed innymi. Wybór obowiązuje tylko dziś (czyści go Poranek).
    /// Widok sprawdza wcześniej RationRules.CanToggleRation; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class ToggleRationCommand : IUndoableCommand
    {
        private readonly int residentId;

        public ToggleRationCommand(int residentId)
        {
            this.residentId = residentId;
        }

        public void Execute(GameState state)
        {
            if (!RationRules.CanToggleRation(state, residentId))
                throw new InvalidOperationException("Zmiana racji niedozwolona.");
            Toggle(state);
        }

        public void Undo(GameState state)
        {
            Toggle(state);
        }

        private void Toggle(GameState state)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            resident.RationReserved = !resident.RationReserved;
        }
    }
}
