using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wiersz ulepszenia w oknie Ulepszenia osady: ikona, nazwa, co poprawia, a z prawej koszt i czy da się teraz zbudować. Kliknięcie wybiera.
    /// Zmienia: tylko własne UI. Używane przez: SettlementUpgradesView.
    /// </summary>
    public class SettlementUpgradeRowView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text summaryLabel;
        [SerializeField] private TMP_Text stateLabel;
        [SerializeField] private Button button;

        private string upgradeId;

        public event Action<string> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(upgradeId));
        }

        public void Bind(GameState state, SettlementUpgradeDefinition upgrade, bool selected)
        {
            upgradeId = upgrade.Id;
            icon.sprite = UiItemIcons.Get(upgrade.Id);
            nameLabel.text = upgrade.Name;
            summaryLabel.text = UiSettlementUpgradeText.Summary(state, upgrade);
            stateLabel.text = UiSettlementUpgradeText.RowState(state, upgrade);
            UiSkin.PaintOutlined(background, fill, selected ? UiColors.Primary : UiColors.ControlBorder,
                selected ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
        }
    }
}
