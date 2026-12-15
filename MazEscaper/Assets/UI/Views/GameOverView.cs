using System;
using System.Text;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran końca gry (GDD 1.6, 10.2): wynik, dlaczego, krótkie podsumowanie i "Nowa gra".
    /// Zasłania resztę interfejsu (leży nad nim w hierarchii), więc po końcu gry nic innego nie da się kliknąć.
    /// Komponent siedzi na zawsze aktywnym obiekcie, a włączana jest tylko zasłona (overlay).
    /// </summary>
    public class GameOverView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button newGameButton;

        public event Action NewGameRequested;

        private void Awake()
        {
            newGameButton.onClick.AddListener(() => NewGameRequested?.Invoke());
        }

        public override void Render(GameState state)
        {
            overlay.SetActive(state.IsOver);
            if (!state.IsOver)
                return;
            titleText.text = state.Outcome == GameOutcome.Escaped ? "Ucieczka!" : "Koniec";
            bodyText.text = Body(state);
        }

        private static string Body(GameState state)
        {
            var b = new StringBuilder();
            switch (state.Outcome)
            {
                case GameOutcome.Escaped:
                    b.AppendLine($"Wyprawa dotarla do Wyjscia dnia {state.CurrentDay}. Osada opuszcza labirynt.");
                    break;
                case GameOutcome.AllDead:
                    b.AppendLine($"Dnia {state.CurrentDay} zmarl ostatni mieszkaniec.");
                    break;
                default:
                    b.AppendLine($"Labirynt zamknal sie dnia {state.CurrentDay}, zanim osada znalazla droge wyjscia.");
                    if (!EscapeRules.IsExitOpen(state))
                        b.AppendLine(UiStyle.Secondary("Element ucieczki czekal w Komorze mechanizmu."));
                    break;
            }
            b.AppendLine();
            b.AppendLine(UiStyle.Row("Przezyli", $"<b>{state.Residents.Count}</b>", 40));
            b.AppendLine(UiStyle.Row("Polegli", $"<b>{state.Fallen.Count}</b>", 40));
            int mapped = LabyrinthRules.CountInState(state.Labyrinth, SectorState.Mapped)
                + LabyrinthRules.CountInState(state.Labyrinth, SectorState.Explored) - 1;
            b.AppendLine(UiStyle.Row("Sektory", $"<b>{mapped}</b> {UiStyle.Secondary($"z {state.Labyrinth.Size * state.Labyrinth.Size - 1}")}", 40));
            int expeditions = 0;
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsFinished)
                    expeditions++;
            }
            b.Append(UiStyle.Row("Wyprawy", $"<b>{expeditions}</b>", 40));
            return b.ToString();
        }
    }
}
