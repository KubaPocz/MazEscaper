using System;
using System.Collections;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: pauza pod Esc. Klawisz najpierw zamyka to, co jest otwarte na wierzchu, a dopiero bez okien otwiera pauzę.
    /// W menu głównym pauzy nie ma. Tło to rozmyty obraz gry (BlurredScreen).
    /// Zmienia: GamePause i własne UI; wyjście do menu zgłasza MenuRequested. Używane przez: GameController.
    /// </summary>
    public class PauseView : GameView
    {
        [SerializeField] private InputActionReference action;
        [SerializeField] private WindowView window;
        [SerializeField] private BlurredScreen background;
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private SettingsView settings;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private WindowGroup windowGroup;
        [Tooltip("Okna spoza grupy, od wierzchu, które Esc zamyka przed otwarciem pauzy.")]
        [SerializeField] private WindowView[] closedFirst;

        private bool opening;

        public event Action MenuRequested;

        private void Awake()
        {
            resumeButton.onClick.AddListener(window.Close);
            settingsButton.onClick.AddListener(settings.Open);
            menuButton.onClick.AddListener(OnMenuClicked);
            window.Closed += OnClosed;
        }

        private void OnEnable()
        {
            action.action.performed += OnPressed;
            action.action.Enable();
        }

        private void OnDisable()
        {
            action.action.performed -= OnPressed;
            action.action.Disable();
            GamePause.Set(false);
        }

        private void OnDestroy()
        {
            window.Closed -= OnClosed;
        }

        public override void Render(GameState state)
        {
            dayText.text = GameplayUi.IsRunning(state) ? UiDayText.Progress(state) : "";
            dayText.gameObject.SetActive(dayText.text.Length > 0);
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            if (opening || CloseTop() || menu.IsOpen)
                return;
            StartCoroutine(Open());
        }

        private bool CloseTop()
        {
            foreach (WindowView open in closedFirst)
            {
                if (!open.IsOpen)
                    continue;
                open.Close();
                return true;
            }
            return windowGroup.CloseCurrent();
        }

        // Obraz pod oknem powstaje na koniec klatki, zanim okno go zasłoni.
        private IEnumerator Open()
        {
            opening = true;
            yield return background.Capture();
            opening = false;
            window.Open();
            GamePause.Set(true);
        }

        private void OnClosed()
        {
            GamePause.Set(false);
            background.Release();
        }

        private void OnMenuClicked()
        {
            window.Close();
            MenuRequested?.Invoke();
        }
    }
}
