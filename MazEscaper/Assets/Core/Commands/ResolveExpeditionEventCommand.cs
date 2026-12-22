using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: decyzja gracza w zdarzeniu wyprawy (GDD 7.1): opcja i to, czym się płaci (osoba albo kości z puli). Nie da się jej
    /// cofnąć: skutek może losować (kto ranny), a cofnięcie pozwalałoby losować do skutku. Widok sprawdza wcześniej ExpeditionEventRules.BlockReason.
    /// </summary>
    public class ResolveExpeditionEventCommand : ICommand
    {
        private readonly int expeditionId;
        private readonly string optionId;
        private readonly IReadOnlyList<int> dice;
        private readonly int? memberId;

        public ExpeditionEventInstance Resolved { get; private set; }

        public ResolveExpeditionEventCommand(int expeditionId, string optionId, IReadOnlyList<int> dice = null, int? memberId = null)
        {
            this.expeditionId = expeditionId;
            this.optionId = optionId;
            this.memberId = memberId;
            this.dice = dice != null ? new List<int>(dice) : new List<int>();
        }

        public void Execute(GameState state)
        {
            ExpeditionChoiceBlockReason reason = ExpeditionEventRules.BlockReason(state, expeditionId, optionId, dice, memberId);
            if (reason != ExpeditionChoiceBlockReason.None)
                throw new InvalidOperationException($"Nie mozna wybrac opcji '{optionId}': {reason}.");
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId);
            Resolved = ExpeditionEventSystem.Choose(state, expedition, optionId, dice, memberId);
        }
    }
}
