using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz wybiera porcję żywności na dziś (GDD 4.5). Obowiązuje do wieczora; Poranek wraca do zwykłej.
    /// Widok sprawdza wcześniej PortionRules.CanChoose; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class SetPortionCommand : IUndoableCommand
    {
        private readonly FoodPortion portion;
        private FoodPortion previous;

        public SetPortionCommand(FoodPortion portion)
        {
            this.portion = portion;
        }

        public void Execute(GameState state)
        {
            if (!PortionRules.CanChoose(state, portion))
                throw new InvalidOperationException($"Nie mozna wybrac porcji {portion}.");
            previous = state.Portion;
            state.Portion = portion;
        }

        public void Undo(GameState state)
        {
            state.Portion = previous;
        }
    }
}
