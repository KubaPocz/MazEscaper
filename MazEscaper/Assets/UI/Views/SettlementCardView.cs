using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: ulepszenia na karcie Osada: co się buduje z postępem i co już stoi. Okno otwiera przycisk na karcie (WindowToggleButton),
    /// a wydarzenia w osadzie pokazuje osobno EventBarView.
    /// Wejście: stan gry. Zmienia: tylko własne UI.
    /// </summary>
    public class SettlementCardView : GameView
    {
        [SerializeField] private TMP_Text constructionText;
        [SerializeField] private ProgressPipsView pips;
        [SerializeField] private TMP_Text builtText;

        public override void Render(GameState state)
        {
            string construction = UiSettlementUpgradeText.CardConstruction(state);
            constructionText.transform.parent.gameObject.SetActive(construction.Length > 0);
            constructionText.text = construction;
            if (state.Construction != null)
                pips.Show(SettlementUpgradeRules.DiceWithToday(state), state.Config.ConstructionDice);
            else
                pips.Hide();
            builtText.text = UiSettlementUpgradeText.CardBuilt(state);
            builtText.gameObject.SetActive(builtText.text.Length > 0);
        }
    }
}
