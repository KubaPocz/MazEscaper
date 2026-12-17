using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: stopka obok przycisku końca fazy: stan magazynu jutro rano przy obecnym planie
    /// i dlaczego nie można iść dalej (np. ekipa czeka na decyzję).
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
            text.text = forecast + blocked;
        }
    }
}
