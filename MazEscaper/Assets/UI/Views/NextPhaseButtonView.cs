using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: napis na przycisku zmiany fazy mówi, co się stanie po kliknięciu (np. "Zakoncz dzien").
    /// Wejście: state.Phase. Zmienia: tylko tekst przycisku.
    /// </summary>
    public class NextPhaseButtonView : GameView
    {
        [SerializeField] private TMP_Text label;

        public override void Render(GameState state)
        {
            label.text = UiText.NextPhaseAction(state.Phase);
        }
    }
}
