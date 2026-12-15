using System;

namespace Core
{
    /// <summary>
    /// Rola: decyzja gracza w zdarzeniu wyprawy (GDD 7.1). Nie da się jej cofnąć: wynik to rzut kośćmi,
    /// a cofnięcie pozwalałoby losować do skutku. Widok sprawdza wcześniej ExpeditionEventRules.BlockReason.
    /// </summary>
    public class ResolveExpeditionEventCommand : ICommand
    {
        private readonly int expeditionId;
        private readonly string optionId;

        public ExpeditionEventInstance Resolved { get; private set; }

        public ResolveExpeditionEventCommand(int expeditionId, string optionId)
        {
            this.expeditionId = expeditionId;
            this.optionId = optionId;
        }

        public void Execute(GameState state)
        {
            ExpeditionChoiceBlockReason reason = ExpeditionEventRules.BlockReason(state, expeditionId, optionId);
            if (reason != ExpeditionChoiceBlockReason.None)
                throw new InvalidOperationException($"Nie mozna wybrac opcji '{optionId}': {reason}.");
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId);
            Resolved = ExpeditionEventSystem.Choose(state, expedition, optionId);
        }
    }
}
