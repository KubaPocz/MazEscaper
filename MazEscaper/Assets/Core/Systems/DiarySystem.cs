namespace Core
{
    /// <summary>
    /// Rola: kartki z dziennika poprzedniej osady (GDD 8.2): zmapowany punkt orientacyjny daje swoją kartkę razem ze wskazówką.
    /// Zmienia: GameState.Pages, przez ClueSystem Clues. Używane przez: ExpeditionSystem.
    /// </summary>
    public static class DiarySystem
    {
        // Zwraca wskazówkę z kartki; null = nic nowego.
        public static Clue Find(GameState state, Sector landmark)
        {
            int[] before = CandidateCounts(state);
            Clue clue = ClueSystem.FromLandmark(state, landmark);
            if (state.Content.FindPage(landmark.Landmark) != null && state.Pages.TrueForAll(page => page.Landmark != landmark.Landmark))
            {
                state.Pages.Add(new FoundPage(landmark.Landmark, state.CurrentDay, clue,
                    clue != null ? before[(int)clue.Goal] : 0, clue != null ? ClueRules.Candidates(state, clue.Goal).Count : 0));
            }
            return clue;
        }

        private static int[] CandidateCounts(GameState state)
        {
            var counts = new int[(int)SectorLocation.Exit + 1];
            foreach (Sector goal in ClueRules.SearchedGoals(state))
                counts[(int)goal.Location] = ClueRules.Candidates(state, goal.Location).Count;
            return counts;
        }
    }
}
