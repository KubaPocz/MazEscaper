using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: raport wieczorny otwiera się sam raz na wieczór (GDD 3.7: gracz ma go zobaczyć);
    /// potem z przycisku "Raport" na górnym pasku. Rano zamyka się sam, żeby nie zasłaniał nowego dnia.
    /// Przycisk "Zaplanuj wyprawe" (wieczorem, gdy można kogoś wysłać) zamyka okno i pokazuje mapę.
    /// </summary>
    public class EveningReportWindow : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private Button planButton;
        [SerializeField] private CenterTabsView tabs;

        private int openedOnDay = -1;
        private Phase? lastPhase;

        private void Awake()
        {
            planButton.onClick.AddListener(PlanExpedition);
        }

        private void PlanExpedition()
        {
            window.Close();
            tabs.ShowLabyrinth();
        }

        public override void Render(GameState state)
        {
            planButton.gameObject.SetActive(state.Phase == Phase.Evening && !state.IsOver && ExpeditionRules.FindActive(state) == null);
            bool phaseChanged = lastPhase != state.Phase;
            lastPhase = state.Phase;
            if (phaseChanged && state.Phase != Phase.Evening)
                window.Close();
            if (state.Phase != Phase.Evening || state.EveningReport == null || openedOnDay == state.CurrentDay)
                return;
            openedOnDay = state.CurrentDay;
            window.Open();
        }
    }
}
