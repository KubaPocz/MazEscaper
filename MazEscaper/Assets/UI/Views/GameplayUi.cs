using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: chowa interfejs rozgrywki pod menu głównym, ekranem nowej gry i zakończeniem, bo grają one na tle samej osady.
    /// Przezroczystość zamiast wyłączania obiektów: widoki pod spodem działają dalej i same decydują, co pokazać.
    /// Zmienia: tylko widoczność podanych warstw. Używane przez: GameController (lista widoków).
    /// </summary>
    public class GameplayUi : GameView
    {
        [SerializeField] private CanvasGroup[] layers;
        [SerializeField] private MainMenuView menu;

        /// <summary>Czy gra trwa: komplet części wybrany, a wyniku jeszcze nie ma.</summary>
        public static bool IsRunning(GameState state)
        {
            return state.StartingKits.Count == 0 && !state.IsOver;
        }

        public override void Render(GameState state)
        {
            bool shown = IsRunning(state) && !menu.IsOpen;
            foreach (CanvasGroup layer in layers)
            {
                layer.alpha = shown ? 1 : 0;
                layer.interactable = shown;
                layer.blocksRaycasts = shown;
            }
        }
    }
}
