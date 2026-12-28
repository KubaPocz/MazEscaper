using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Ulepszenia osady (GDD 4.2): z lewej lista ulepszeń w grupach, z prawej opis wybranego i przycisk budowy.
    /// Otwiera je w każdej fazie przycisk w panelu "Dzis w osadzie". Zacząć budowę można tylko w dzień.
    /// Zmienia: tylko własne UI; decyzję wysyła zdarzeniami BuildRequested i CancelRequested do GameController.
    /// Co wolno, mówi SettlementUpgradeRules, a co napisać, UiSettlementUpgradeText.
    /// </summary>
    public class SettlementUpgradesView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text materialsText;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private SettlementUpgradeRowView rowPrefab;
        [Tooltip("Naglowek grupy: pierwszy z listy, kolejne powstaja z niego.")]
        [SerializeField] private TMP_Text groupLabel;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private ProgressPipsView pips;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button buildButton;
        [SerializeField] private TMP_Text buildLabel;

        public event Action<string> BuildRequested;
        public event Action CancelRequested;

        private readonly List<SettlementUpgradeRowView> rows = new List<SettlementUpgradeRowView>();
        private readonly List<SettlementUpgradeDefinition> listed = new List<SettlementUpgradeDefinition>();
        private SettlementUpgradeDefinition selected;
        private GameState state;

        private void Awake()
        {
            window.Opened += OnOpened;
            buildButton.onClick.AddListener(OnBuildClicked);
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
            if (rows.Count == 0)
                BuildList();
            for (int i = 0; i < rows.Count; i++)
                rows[i].Bind(state, listed[i], listed[i].Id == selected.Id);
        }

        // Lista powstaje raz: nagłówek grupy, a pod nim jej ulepszenia w kolejności z treści gry.
        private void BuildList()
        {
            foreach (UpgradeGroup group in (UpgradeGroup[])Enum.GetValues(typeof(UpgradeGroup)))
            {
                TMP_Text label = listed.Count == 0 ? groupLabel : Instantiate(groupLabel, rowsContainer);
                label.text = UiSettlementUpgradeText.GroupName(group);
                foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
                {
                    if (UiSettlementUpgradeText.Group(upgrade) != group)
                        continue;
                    SettlementUpgradeRowView row = Instantiate(rowPrefab, rowsContainer);
                    row.Clicked += OnRowClicked;
                    rows.Add(row);
                    listed.Add(upgrade);
                }
            }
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
            messageText.text = reason == ConstructionBlockReason.None
                ? $"{UiSettlementUpgradeText.ReplaceNote(state, selected)} {UiSettlementUpgradeText.LeftoverWarning(state, selected)}".Trim()
                : UiSettlementUpgradeText.BlockReasonText(state, selected, reason);
            buildButton.gameObject.SetActive(reason != ConstructionBlockReason.AlreadyBuilt);
            buildButton.interactable = reason == ConstructionBlockReason.None || IsCancelable();
            buildLabel.text = UiSettlementUpgradeText.BuildButton(state, selected);
        }

        // Wybrana budowa trwa, ale nikt jeszcze przy niej nie pracował: przycisk pozwala z niej zrezygnować.
        private bool IsCancelable()
        {
            return UiSettlementUpgradeText.IsInProgress(state, selected) && SettlementUpgradeRules.CanCancel(state);
        }

        private void OnBuildClicked()
        {
            if (IsCancelable())
                CancelRequested?.Invoke();
            else
                BuildRequested?.Invoke(selected.Id);
        }

        private void OnRowClicked(string upgradeId)
        {
            selected = state.Content.FindSettlementUpgrade(upgradeId);
            Refresh();
        }
    }
}
