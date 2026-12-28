using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Ulepszenia osady (GDD 4.2): z lewej lista ulepszeń, z prawej opis wybranego i przycisk budowy.
    /// Otwiera je w każdej fazie przycisk na karcie Osada, a w dzień także nagłówek kolumny Budowa. Zacząć budowę można tylko w dzień.
    /// Zmienia: tylko własne UI; decyzję wysyła zdarzeniem BuildRequested do GameController.
    /// Co wolno, mówi SettlementUpgradeRules, a co napisać, UiSettlementUpgradeText.
    /// </summary>
    public class SettlementUpgradesView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text materialsText;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private SettlementUpgradeRowView rowPrefab;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private ProgressPipsView pips;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button buildButton;
        [SerializeField] private TMP_Text buildLabel;

        public event Action<string> BuildRequested;

        private readonly List<SettlementUpgradeRowView> rows = new List<SettlementUpgradeRowView>();
        private SettlementUpgradeDefinition selected;
        private GameState state;

        private void Awake()
        {
            window.Opened += OnOpened;
            buildButton.onClick.AddListener(() => BuildRequested?.Invoke(selected.Id));
        }

        private void OnDestroy()
        {
            window.Opened -= OnOpened;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        public void Open()
        {
            window.Open();
        }

        // Na wierzchu to, co się buduje; inaczej zostaje poprzedni wybór.
        private void OnOpened()
        {
            selected = SettlementUpgradeRules.InProgress(state) ?? selected ?? state.Content.SettlementUpgrades[0];
            Refresh();
        }

        private void Refresh()
        {
            materialsText.text = UiWorkshopText.Materials(state);
            ShowRows();
            ShowDetails();
        }

        private void ShowRows()
        {
            IReadOnlyList<SettlementUpgradeDefinition> upgrades = state.Content.SettlementUpgrades;
            while (rows.Count < upgrades.Count)
            {
                SettlementUpgradeRowView row = Instantiate(rowPrefab, rowsContainer);
                row.Clicked += OnRowClicked;
                rows.Add(row);
            }
            for (int i = 0; i < upgrades.Count; i++)
                rows[i].Bind(state, upgrades[i], upgrades[i].Id == selected.Id);
        }

        private void ShowDetails()
        {
            icon.sprite = UiItemIcons.Get(selected.Id);
            titleText.text = selected.Name;
            bodyText.text = UiSettlementUpgradeText.Details(state, selected);
            if (UiSettlementUpgradeText.IsInProgress(state, selected))
                pips.Show(SettlementUpgradeRules.DiceWithToday(state), state.Config.ConstructionDice);
            else
                pips.Hide();

            ConstructionBlockReason reason = SettlementUpgradeRules.BlockReason(state, selected.Id);
            messageText.text = UiSettlementUpgradeText.BlockReasonText(state, selected, reason);
            buildButton.gameObject.SetActive(reason != ConstructionBlockReason.AlreadyBuilt);
            buildButton.interactable = reason == ConstructionBlockReason.None;
            buildLabel.text = UiSettlementUpgradeText.BuildButton(state, selected);
        }

        private void OnRowClicked(string upgradeId)
        {
            selected = state.Content.FindSettlementUpgrade(upgradeId);
            Refresh();
        }
    }
}
