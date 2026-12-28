using Core;

namespace UI
{
    /// <summary>
    /// Rola: przy której podpowiedzi jest gracz. Następna przychodzi po zrobieniu tego, o czym mówi poprzednia,
    /// a wieczór przeskakuje od razu do raportu. Niczego nie blokuje i nie wymusza kolejności.
    /// Zmienia: tylko własny krok. Używane przez: TutorialView.
    /// </summary>
    public class TutorialProgress
    {
        private const int TutorialDay = 1;

        /// <summary>null: samouczek się skończył.</summary>
        public TutorialStep? Step { get; private set; } = TutorialStep.Die;

        public static bool CanStart(GameState state)
        {
            return GameplayUi.IsRunning(state) && state.CurrentDay == TutorialDay;
        }

        public void Follow(GameState state)
        {
            if (!CanStart(state))
                Finish();
            else if (Step.HasValue && state.Phase == Phase.Evening)
                Step = TutorialStep.Report;
            else if (state.Assignments.Entries.Count > 0)
                Pass(TutorialStep.Die);
            if (ExpeditionRules.FindActive(state) != null)
                Pass(TutorialStep.Labyrinth);
        }

        public void SawDetails()
        {
            Pass(TutorialStep.Details);
        }

        public void PickedZone()
        {
            Pass(TutorialStep.Labyrinth);
        }

        public void Finish()
        {
            Step = null;
        }

        private void Pass(TutorialStep done)
        {
            if (Step == done)
                Step = done + 1;
        }
    }
}
