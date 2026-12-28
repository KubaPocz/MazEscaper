using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran nowej gry (GDD 4.10): kim są osadnicy i który z dwóch kompletów części zabierają. Zasłania resztę,
    /// dopóki gracz nie wybierze. Komponent siedzi na zawsze aktywnym obiekcie, włączana jest tylko zasłona (overlay).
    /// Zmienia: tylko własne UI; wybór wysyła zdarzeniem KitChosen do GameController.
    /// </summary>
    public class StartScreenView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text introText;
        [SerializeField] private RectTransform settlersContainer;
        [SerializeField] private SettlerCardView settlerPrefab;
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
            introText.text = $"{state.Config.ClosingCounterDays} dni do zamkniecia labiryntu. Znajdz element w Komorze mechanizmu i wyprowadz wszystkich.";
            settlers.Show(state.Residents, (view, resident) => view.Show(resident));
            kits.Show(state.StartingKits, (view, id) => view.Show(state.Content, state.Content.FindEquipment(id), id == selectedId));
            startLabel.text = $"Zaczynamy z: {state.Content.FindEquipment(selectedId).Name}";
        }

        private void OnKitClicked(string equipmentId)
        {
            selectedId = equipmentId;
            Refresh();
        }
    }
}
