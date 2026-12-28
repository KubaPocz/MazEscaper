using System;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: raport wieczorny otwiera się sam raz na wieczór (GDD 3.7: gracz ma go zobaczyć);
    /// potem z przycisku "Raport" na górnym pasku (wysuwa się z prawej). Rano zamyka się sam, żeby nie zasłaniał nowego dnia.
    /// Przycisk "Zaplanuj wyprawe" (wieczorem, gdy można kogoś wysłać) zamyka okno i pokazuje mapę.
    /// </summary>
    public class EveningReportWindow : GameView
    {
        [SerializeField] private WindowView window;
        [Tooltip("Przyciski wieczoru: plan wyprawy i nowy dzień (okno zasłania zwykły przycisk).")]
        [SerializeField] private GameObject footer;
        [SerializeField] private Button planButton;

        private int openedOnDay = -1;
        private Phase? lastPhase;

        /// <summary>Gracz chce wybrać cel wyprawy.</summary>
        public event Action PlanRequested;

        private void Awake()
        {
            planButton.onClick.AddListener(() => PlanRequested?.Invoke());
        }

        public override void Render(GameState state)
        {
            footer.SetActive(state.Phase == Phase.Evening && !state.IsOver);
            planButton.gameObject.SetActive(ExpeditionRules.FindActive(state) == null);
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
