using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: menu główne na tle osady nocą. "Kontynuuj" z dniem i twarzami osadników jest tylko wtedy, gdy jest co kontynuować.
    /// Komponent siedzi na zawsze aktywnym obiekcie, włączana jest tylko zasłona (overlay).
    /// Zmienia: tylko własne UI; wybór gracza zgłasza zdarzeniami. Na liście widoków stoi pierwszy, bo inne pytają o IsOpen.
    /// Używane przez: GameController, GameplayUi, StartScreenView, World.SceneShots, World.SettlementAtmosphere.
    /// </summary>
    public class MainMenuView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueNote;
        [SerializeField] private RectTransform peopleContainer;
        [SerializeField] private PortraitView portraitPrefab;
        [SerializeField] private Button newGameButton;
        [SerializeField] private TMP_Text newGameLabel;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private SettingsView settings;

        private ViewPool<PortraitView> portraits;

        public bool IsOpen { get; private set; }

        public event Action ContinueRequested;
        public event Action NewGameRequested;

        private void Awake()
        {
            portraits = new ViewPool<PortraitView>(portraitPrefab, peopleContainer);
            continueButton.onClick.AddListener(() => ContinueRequested?.Invoke());
            newGameButton.onClick.AddListener(() => NewGameRequested?.Invoke());
            settingsButton.onClick.AddListener(settings.Open);
            quitButton.onClick.AddListener(Application.Quit);
            versionText.text = $"wersja {Application.version}";
        }

        /// <summary>Resztę ekranu zmienia dopiero następne odświeżenie widoków.</summary>
        public void SetOpen(bool open)
        {
            IsOpen = open;
        }

        public override void Render(GameState state)
        {
            overlay.SetActive(IsOpen);
            if (!IsOpen)
                return;
            bool running = GameplayUi.IsRunning(state);
            continueButton.gameObject.SetActive(running);
            UiSkin.PaintSurface(newGameButton.image, running ? UiColors.ToggleOff : UiColors.Primary, UiSkin.RowScale);
            newGameLabel.fontStyle = running ? FontStyles.Normal : FontStyles.Bold;
            if (!running)
                return;
            continueNote.text = UiDayText.Progress(state);
            portraits.Show(state.Residents, (view, resident) => view.Show(UiPortraits.Of(state, resident.Id)));
        }
    }
}
