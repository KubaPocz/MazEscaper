using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: róg górnego paska: który dzień, ile zostało do zamknięcia labiryntu i czy trwa Dzień, czy Wieczór.
    /// Zmienia: tylko własne UI. Używane przez: GameController (lista widoków). Teksty: UiDayText.
    /// </summary>
    public class DayBoxView : GameView
    {
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text leftText;
        [SerializeField] private PhasePillView[] pills;
        [SerializeField] private TooltipTrigger tooltip;

        public override void Render(GameState state)
        {
            dayText.text = $"Dzien {state.CurrentDay}";
            leftText.text = UiDayText.Left(state);
            foreach (PhasePillView pill in pills)
                pill.Render(state);
            tooltip.Text = UiDayText.Tooltip(state);
        }
    }
}
