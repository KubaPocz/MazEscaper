using System;

namespace Core
{
    /// <summary>
    /// Rola: przejście do następnej fazy. Niedozwolone (decyzja w labiryncie czeka) to błąd programisty:
    /// widok sprawdza wcześniej PhaseRules.CanAdvance.
    /// </summary>
    public class AdvancePhaseCommand : ICommand
    {
        public void Execute(GameState gameState)
        {
            PhaseBlockReason reason = PhaseRules.BlockReason(gameState);
            if (reason != PhaseBlockReason.None)
                throw new InvalidOperationException($"Nie mozna zakonczyc fazy: {reason}.");
            PhaseSystem.NextPhase(gameState);
        }
    }
}
