using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: chowa interfejs rozgrywki pod ekranem nowej gry i zakończeniem, bo grają one na tle samej osady.
    /// Przezroczystość zamiast wyłączania obiektów: widoki pod spodem działają dalej i same decydują, co pokazać.
    /// Zmienia: tylko widoczność podanych warstw. Używane przez: GameController (lista widoków).
    /// </summary>
    public class GameplayUi : GameView
    {
        [SerializeField] private CanvasGroup[] layers;

        public static bool IsShown(GameState state)
        {
            return state.StartingKits.Count == 0 && !state.IsOver;
        }

        public override void Render(GameState state)
        {
            bool shown = IsShown(state);
            foreach (CanvasGroup layer in layers)
            {
                layer.alpha = shown ? 1 : 0;
                layer.interactable = shown;
                layer.blocksRaycasts = shown;
            }
        }
    }
}
