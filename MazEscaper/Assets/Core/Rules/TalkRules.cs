namespace Core
{
    /// <summary>
    /// Rola: Rozmowa: osoba z kością na tej czynności uspokaja najbardziej zestresowaną inną osobę w osadzie.
    /// Rozmówcę wybiera reguła (najwyższy stres, przy remisie niższe id), więc skutek widać przed położeniem kości.
    /// Zmienia: nic. Używane przez: ActionRules, AssignmentRules, StressRules, widoki, bot.
    /// </summary>
    public static class TalkRules
    {
        private const int NoTalker = -1;

        // Z kim porozmawia ta osoba albo null, gdy nikt inny w osadzie nie ma stresu.
        public static Resident Partner(GameState state, int talkerId)
        {
            Resident best = null;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (resident.Id != talkerId && resident.Stress > 0 && (best == null || resident.Stress > best.Stress))
                    best = resident;
            }
            return best;
        }

        // Osoba w osadzie z najwyższym stresem albo null, gdy nikt go nie ma.
        public static Resident MostStressed(GameState state)
        {
            return Partner(state, NoTalker);
        }

        public static bool IsAvailable(GameState state)
        {
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (Partner(state, resident.Id) != null)
                    return true;
            }
            return false;
        }

        // Ulga dla tej osoby z dzisiejszych rozmów.
        public static int Relief(GameState state, Resident listener)
        {
            int relief = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind != ActionKind.Talk)
                    continue;
                foreach (Resident talker in state.Residents)
                {
                    int dice = state.Assignments.DiceCount(talker.Id, action.Id);
                    if (dice > 0 && Partner(state, talker.Id) == listener)
                        relief += dice * action.StressRelief;
                }
            }
            return relief;
        }
    }
}
