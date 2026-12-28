using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran nowej gry (GDD 4.10, 4.11, 5.10): jaka jest sytuacja startowa, kim są osadnicy, czego pragną i który z dwóch kompletów części zabierają. Zasłania resztę,
    /// dopóki gracz nie wybierze. Komponent siedzi na zawsze aktywnym obiekcie, włączana jest tylko zasłona (overlay).
    /// Zmienia: tylko własne UI; wybór wysyła zdarzeniem KitChosen do GameController.
    /// </summary>
    public class StartScreenView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text introText;
        [SerializeField] private GameObject situationCard;
        [SerializeField] private Image situationIcon;
        [SerializeField] private TMP_Text situationName;
        [SerializeField] private TMP_Text situationText;
        [SerializeField] private TMP_Text situationEffects;
        [SerializeField] private RectTransform settlersContainer;
        [SerializeField] private SettlerCardView settlerPrefab;
        [SerializeField] private TMP_Text wishesNote;
        [SerializeField] private RectTransform kitsContainer;
        [SerializeField] private StartKitView kitPrefab;
        [SerializeField] private Button startButton;
        [SerializeField] private TMP_Text startLabel;

        public event Action<string> KitChosen;

        private ViewPool<SettlerCardView> settlers;
        private ViewPool<StartKitView> kits;
        private GameState state;
        private string selectedId;

        private void Awake()
        {
            settlers = new ViewPool<SettlerCardView>(settlerPrefab, settlersContainer);
            kits = new ViewPool<StartKitView>(kitPrefab, kitsContainer, kit => kit.Clicked += OnKitClicked);
            startButton.onClick.AddListener(() => KitChosen?.Invoke(selectedId));
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            bool open = state.StartingKits.Count > 0;
            overlay.SetActive(open);
            if (open)
                Refresh();
        }

        private void Refresh()
        {
            if (!state.StartingKits.Contains(selectedId))
                selectedId = state.StartingKits[0];
            introText.text = $"{SituationRules.ClosingDays(state)} dni do zamkniecia labiryntu. Znajdz element w Komorze mechanizmu i wyprowadz wszystkich.";
            ShowSituation(state.Situation);
            wishesNote.gameObject.SetActive(state.Config.HasWishes);
            wishesNote.text = $"Spelnione pragnienie: {UiWishText.Reward(state.Config)}. Niespelnione nic nie kosztuje.";
            settlers.Show(state.Residents, (view, resident) => view.Show(resident));
            kits.Show(state.StartingKits, (view, id) => view.Show(state.Content, state.Content.FindEquipment(id), id == selectedId));
            startLabel.text = $"Zaczynamy z: {state.Content.FindEquipment(selectedId).Name}";
        }

        private void ShowSituation(StartingSituationDefinition situation)
        {
            situationCard.SetActive(situation != null);
            if (situation == null)
                return;
            situationIcon.sprite = UiItemIcons.Get(situation.Id);
            situationName.text = situation.Name;
            situationText.text = situation.Description;
            situationEffects.text = $"{UiText.Colored(UiColors.WarningHex, $"<b>Trudniej:</b> {situation.HarderText}")}\n{UiText.Colored(UiColors.PositiveStatusHex, $"<b>Latwiej:</b> {situation.EasierText}")}";
        }

        private void OnKitClicked(string equipmentId)
        {
            selectedId = equipmentId;
            Refresh();
        }
    }
}
