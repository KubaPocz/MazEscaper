using System;

namespace Core
{
    /// <summary>
    /// Rola: przerzut jednej wolnej kości z puli ekipy w czasie decyzji. Nie da się go cofnąć (nowy rzut).
    /// Widok sprawdza wcześniej ExpeditionDiceRules.CanReroll.
    /// </summary>
    public class RerollPoolDieCommand : ICommand
    {
        private readonly int expeditionId;
        private readonly int dieIndex;

        public RerollPoolDieCommand(int expeditionId, int dieIndex)
        {
            this.expeditionId = expeditionId;
            this.dieIndex = dieIndex;
        }

        public void Execute(GameState state)
        {
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId)
                ?? throw new InvalidOperationException($"Nieznana wyprawa {expeditionId}.");
            ExpeditionDiceSystem.Reroll(state, expedition, dieIndex);
        }
    }
}
