using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: raport wieczorny otwiera się sam raz na wieczór (GDD 3.7: gracz ma go zobaczyć);
    /// potem z przycisku "Raport" na górnym pasku. Rano zamyka się sam, żeby nie zasłaniał nowego dnia.
    /// </summary>
    public class EveningReportWindow : GameView
    {
        [SerializeField] private WindowView window;

        private int openedOnDay = -1;
        private Phase? lastPhase;

        public override void Render(GameState state)
        {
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
