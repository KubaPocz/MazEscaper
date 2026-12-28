using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz wybiera w oknie Warsztatu, co dziś powstanie i kto to zrobi: zlecenie zastępuje poprzednie, dotychczasowy
    /// rzemieślnik odzyskuje kość, a wskazana osoba kładzie swoją (DiceRules.SuggestedDie). Bez osoby zlecenie czeka na kość.
    /// Widok sprawdza wcześniej WorkshopRules.BlockReason i CrafterBlockReason; niedozwolone wykonanie to błąd programisty.
    /// Bez cofania: gracz zmienia wybór kolejnym zleceniem albo zdejmuje kość z Warsztatu.
    /// </summary>
    public class SetWorkshopOrderCommand : ICommand
    {
        private readonly WorkshopOrder order;
        private readonly int? crafterId;

        public SetWorkshopOrderCommand(WorkshopOrder order, int? crafterId = null)
        {
            this.order = order ?? throw new ArgumentNullException(nameof(order));
            this.crafterId = crafterId;
        }

        public void Execute(GameState state)
        {
            WorkshopBlockReason reason = WorkshopRules.BlockReason(state, order);
            if (reason != WorkshopBlockReason.None)
                throw new InvalidOperationException($"Nie można wybrać tego do zrobienia: {reason}.");
            if (crafterId.HasValue)
            {
                AssignBlockReason crafter = WorkshopRules.CrafterBlockReason(state, order, crafterId.Value);
                if (crafter != AssignBlockReason.None)
                    throw new InvalidOperationException($"Ta osoba nie zrobi zlecenia: {crafter}.");
            }
            state.WorkshopOrder = order;
            if (!crafterId.HasValue)
                return;
            Assignment previousDie = WorkshopRules.CrafterDie(state);
            if (previousDie != null)
                state.Assignments.Remove(previousDie.ResidentId, previousDie.DieIndex);
            string workshopId = WorkshopRules.Action(state.Content).Id;
            Resident crafterResident = AssignmentRules.FindResident(state, crafterId.Value);
            new AssignDieCommand(crafterResident.Id, DiceRules.SuggestedDie(state, crafterResident, workshopId), workshopId).Execute(state);
        }
    }
}
