using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz wybiera w oknie Warsztatu, co dziś powstanie (przedmiot i ulepszenia albo część ze schematu). Wybór czeka, aż ktoś go zrobi.
    /// Widok sprawdza wcześniej WorkshopRules.BlockReason; niedozwolone wykonanie to błąd programisty. Cofnięcie przywraca poprzedni wybór.
    /// </summary>
    public class SetWorkshopOrderCommand : IUndoableCommand
    {
        private readonly WorkshopOrder order;
        private WorkshopOrder previous;

        public SetWorkshopOrderCommand(WorkshopOrder order)
        {
            this.order = order ?? throw new ArgumentNullException(nameof(order));
        }

        public void Execute(GameState state)
        {
            WorkshopBlockReason reason = WorkshopRules.BlockReason(state, order);
            if (reason != WorkshopBlockReason.None)
                throw new InvalidOperationException($"Nie mozna wybrac do zrobienia '{order.EquipmentId ?? order.PartId}': {reason}.");
            previous = state.WorkshopOrder;
            state.WorkshopOrder = order;
        }

        public void Undo(GameState state)
        {
            state.WorkshopOrder = previous;
        }
    }
}
