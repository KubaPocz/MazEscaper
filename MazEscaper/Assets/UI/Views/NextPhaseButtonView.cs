using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przycisk końca dnia i nowego dnia. Gdy ekipa w labiryncie czeka na decyzję, prowadzi do niej
    /// (dnia nie da się wtedy skończyć). O tym, co zostało niezrobione, mówi dymek nad nim (FooterView).
    /// Zmienia: tylko własne UI. Kliknięcie obsługuje GameController.
    /// </summary>
    public class NextPhaseButtonView : GameView
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;

        public override void Render(GameState state)
        {
            PhaseBlockReason reason = PhaseRules.BlockReason(state);
            bool decision = reason == PhaseBlockReason.ExpeditionDecisionPending;
            button.interactable = reason == PhaseBlockReason.None || decision;
            label.text = decision ? "Decyzja w labiryncie" : UiText.NextPhaseAction(state.Phase);
        }
    }
}
