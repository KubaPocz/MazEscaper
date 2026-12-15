using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przycisk następnej fazy. Gdy ekipa w labiryncie czeka na decyzję, dzień nie może się skończyć:
    /// przycisk jest nieaktywny i mówi dlaczego (PhaseRules).
    /// </summary>
    public class NextPhaseButtonView : GameView
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;

        public override void Render(GameState state)
        {
            PhaseBlockReason reason = PhaseRules.BlockReason(state);
            button.interactable = reason == PhaseBlockReason.None;
            label.text = reason == PhaseBlockReason.ExpeditionDecisionPending
                ? "Decyzja w labiryncie"
                : UiText.NextPhaseAction(state.Phase);
        }
    }
}
