using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: stopka obok przycisku końca fazy: dlaczego nie można iść dalej (np. ekipa czeka na decyzję) i co zalecane zostało niezrobione (PhaseReadiness).
    /// </summary>
    public class FooterView : GameView
    {
        [SerializeField] private TMP_Text text;

        public override void Render(GameState state)
        {
            var parts = new List<string>();
            if (PhaseRules.BlockReason(state) == PhaseBlockReason.ExpeditionDecisionPending)
                parts.Add("Dzien skonczysz po decyzji ekipy.");
            foreach (PhaseTodo item in PhaseReadiness.Pending(state))
                parts.Add(UiText.TodoText(state, item));
            text.text = string.Join(UiText.Colored(UiColors.MutedHex, "  ·  "), parts);
        }
    }
}
