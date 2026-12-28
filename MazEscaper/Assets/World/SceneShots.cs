using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: ujęcia kamery pod ekranami, które grają na tle osady: osada w menu, ognisko na początku gry i po przegranej, brama po ucieczce.
    /// Gdy gra się toczy, oddaje kamerę graczowi.
    /// Zmienia: tylko kamerę. Używane przez: GameController (lista widoków, za SettlementWallsView).
    /// </summary>
    public class SceneShots : GameView
    {
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private CameraShot inMenu = new CameraShot(new Vector2(4.4f, 4.4f), 24);
        [SerializeField] private CameraShot start = new CameraShot(Vector2.zero, 6.5f);
        [SerializeField] private CameraShot trapped = new CameraShot(new Vector2(-5, 5), 9);
        [Tooltip("Względem bramy: w bok i w głąb osady.")]
        [SerializeField] private CameraShot escaped = new CameraShot(new Vector2(-7, 11.5f), 17);
        [SerializeField] private EscapeGate gate;

        private GameState shown;

        public override void Render(GameState state)
        {
            bool atOnce = shown != state;
            shown = state;
            if (menu.IsOpen)
                worldCamera.Hold(inMenu, atOnce);
            else if (state.StartingKits.Count > 0)
                worldCamera.Hold(start, atOnce);
            // Cięcie zamiast przelotu: brama bywa po drugiej stronie osady i kamera musiałaby się obrócić.
            else if (state.Outcome == GameOutcome.Escaped)
                ShowEscape();
            else if (state.IsOver)
                worldCamera.Hold(trapped, atOnce);
            else
                worldCamera.Release();
        }

        private void ShowEscape()
        {
            worldCamera.Hold(new CameraShot(gate.PointInside(escaped.Focus), escaped.Size, gate.Turn), true);
            gate.ClearView(Quaternion.Euler(0, worldCamera.NearYaw + gate.Turn, 0) * Vector3.forward);
        }
    }
}
