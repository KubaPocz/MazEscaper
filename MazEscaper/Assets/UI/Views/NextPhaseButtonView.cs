using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przycisk następnej fazy i pasek faz (Poranek › Dzien › Wieczor).
    /// - Gdy ekipa w labiryncie czeka na decyzję, dzień nie może się skończyć: przycisk jest nieaktywny (PhaseRules).
    /// - Gdy zalecane czynności fazy są zrobione (PhaseReadiness), przycisk jest niebieski (akcja główna);
    ///   inaczej szary, ale nadal działa: GameController pyta wtedy "Na pewno?".
    /// </summary>
    public class NextPhaseButtonView : GameView
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text stepsText;

        public override void Render(GameState state)
        {
            PhaseBlockReason reason = PhaseRules.BlockReason(state);
            button.interactable = reason == PhaseBlockReason.None;
            label.text = reason == PhaseBlockReason.ExpeditionDecisionPending
                ? "Decyzja w labiryncie"
                : UiText.NextPhaseAction(state.Phase);
            if (button.targetGraphic != null)
                button.targetGraphic.color = PhaseReadiness.IsReady(state) ? UiColors.Primary : UiColors.ToggleOff;
            if (stepsText != null)
                stepsText.text = UiText.PhaseSteps(state.Phase);
        }
    }
}
