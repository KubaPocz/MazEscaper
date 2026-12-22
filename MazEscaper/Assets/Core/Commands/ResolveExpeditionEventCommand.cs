using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: decyzja gracza w zdarzeniu wyprawy (GDD 7.1): opcja i kości z puli, które na nią idą. Nie da się jej
    /// cofnąć: skutek może losować (kto ranny), a cofnięcie pozwalałoby losować do skutku. Widok sprawdza wcześniej ExpeditionEventRules.BlockReason.
    /// </summary>
    public class ResolveExpeditionEventCommand : ICommand
    {
        private readonly int expeditionId;
        private readonly string optionId;
        private readonly IReadOnlyList<int> dice;

        public ExpeditionEventInstance Resolved { get; private set; }

        public ResolveExpeditionEventCommand(int expeditionId, string optionId, IReadOnlyList<int> dice = null)
        {
            this.expeditionId = expeditionId;
            this.optionId = optionId;
            this.dice = dice != null ? new List<int>(dice) : new List<int>();
        }

        public void Execute(GameState state)
        {
            ExpeditionChoiceBlockReason reason = ExpeditionEventRules.BlockReason(state, expeditionId, optionId, dice);
            if (reason != ExpeditionChoiceBlockReason.None)
                throw new InvalidOperationException($"Nie mozna wybrac opcji '{optionId}': {reason}.");
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId);
            Resolved = ExpeditionEventSystem.Choose(state, expedition, optionId, dice);
        }
    }
}
