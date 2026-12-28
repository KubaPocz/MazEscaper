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
    /// Otwiera się w każdej fazie: przyciskiem na górnym pasku albo kliknięciem placu. Zacząć budowę można tylko w dzień.
    /// Zmienia: tylko własne UI; decyzję wysyła zdarzeniami BuildRequested i CancelRequested do GameController.
    /// Co wolno, mówi SettlementUpgradeRules, a co napisać, UiSettlementUpgradeText.
    /// </summary>
    public class SettlementUpgradesView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private SettlementUpgradeRowView rowPrefab;
        [Tooltip("Nagłówek grupy: pierwszy z listy, kolejne powstają z niego.")]
        [SerializeField] private TMP_Text groupLabel;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private RectTransform changesContainer;
        [SerializeField] private UpgradeChangeView changePrefab;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private GameObject workBlock;
        [SerializeField] private TMP_Text workText;
        [SerializeField] private ProgressPipsView pips;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button buildButton;
        [SerializeField] private TMP_Text buildLabel;

        public event Action<string> BuildRequested;
        public event Action CancelRequested;

        private readonly List<SettlementUpgradeRowView> rows = new List<SettlementUpgradeRowView>();
        private readonly List<SettlementUpgradeDefinition> listed = new List<SettlementUpgradeDefinition>();
        private ViewPool<UpgradeChangeView> changes;
        private SettlementUpgradeDefinition selected;
        private GameState state;

        private void Awake()
        {
            changes = new ViewPool<UpgradeChangeView>(changePrefab, changesContainer);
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
            bodyText.text = selected.Description;
            changes.Show(UiSettlementUpgradeText.Changes(state, selected), (view, change) => view.Show(change));
            costText.text = UiSettlementUpgradeText.CostNote(state, selected);
            bool inProgress = UiSettlementUpgradeText.IsInProgress(state, selected);
            workBlock.SetActive(inProgress);
            if (inProgress)
            {
                workText.text = $"{UiSettlementUpgradeText.Progress(state)} kości";
                pips.Show(SettlementUpgradeRules.DiceWithToday(state), state.Config.ConstructionDice);
            }

            ConstructionBlockReason reason = SettlementUpgradeRules.BlockReason(state, selected.Id);
            messageText.text = reason == ConstructionBlockReason.None
                ? $"{UiSettlementUpgradeText.ReplaceNote(state, selected)} {UiSettlementUpgradeText.LeftoverWarning(state, selected)}".Trim()
                : UiSettlementUpgradeText.BlockReasonText(state, selected, reason);
            messageText.gameObject.SetActive(messageText.text.Length > 0);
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
