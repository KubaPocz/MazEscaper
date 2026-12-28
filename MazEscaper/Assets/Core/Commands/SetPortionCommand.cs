using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz wybiera porcję żywności na dziś (GDD 4.5). Obowiązuje do wieczora; nowy dzień wraca do zwykłej.
    /// Widok sprawdza wcześniej PortionRules.CanChoose; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class SetPortionCommand : ICommand
    {
        private readonly FoodPortion portion;

        public SetPortionCommand(FoodPortion portion)
        {
            this.portion = portion;
        }

        public void Execute(GameState state)
        {
            if (!PortionRules.CanChoose(state, portion))
                throw new InvalidOperationException($"Nie mozna wybrac porcji {portion}.");
            state.Portion = portion;
        }
    }
}
