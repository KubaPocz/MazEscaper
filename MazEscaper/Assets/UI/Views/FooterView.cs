using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: stopka obok przycisku końca fazy: stan magazynu jutro rano przy obecnym planie,
    /// dlaczego nie można iść dalej (np. ekipa czeka na decyzję) i co zalecane zostało niezrobione (PhaseReadiness).
    /// </summary>
    public class FooterView : GameView
    {
        [SerializeField] private TMP_Text text;

        public override void Render(GameState state)
        {
            string forecast = UiTooltips.TomorrowForecast(state);
            string blocked = PhaseRules.BlockReason(state) == PhaseBlockReason.ExpeditionDecisionPending
                ? UiText.Colored(UiColors.MutedHex, "  ·  dzien skonczysz po decyzji ekipy")
                : "";
            string todo = "";
            foreach (PhaseTodo item in PhaseReadiness.Pending(state))
                todo += UiText.Colored(UiColors.MutedHex, "  ·  " + UiText.TodoText(state, item));
            text.text = forecast + blocked + todo;
        }
    }
}
