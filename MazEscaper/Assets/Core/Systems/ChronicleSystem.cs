namespace Core
{
    /// <summary>
    /// Rola: dopisuje ważne zdarzenia do kroniki gry (GDD 8.3). Zmienia: GameState.Chronicle.
    /// Używane przez: systemy, w których te zdarzenia się dzieją.
    /// </summary>
    public static class ChronicleSystem
    {
        public static void Add(GameState state, ChronicleKind kind, Resident resident = null, string detail = "")
        {
            state.Chronicle.Add(new ChronicleEntry(state.CurrentDay, kind, resident?.Id, detail));
        }

        // Braki i dni wolne w osadzie, rozliczane raz na wieczór.
        public static void Evening(GameState state, EveningReport report)
        {
            if (report.HungryResidentIds.Count > 0)
                Add(state, ChronicleKind.FoodShortage);
            if (report.ThirstyResidentIds.Count > 0)
                Add(state, ChronicleKind.WaterShortage);
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (ActivityRules.IsDayOff(state, resident.Id))
                    Add(state, ChronicleKind.DayOff, resident);
            }
        }

        // Rana i Ciężka rana trafiają do historii osoby, inne statusy nie.
        public static void StatusGranted(GameState state, Resident resident, StatusDefinition status)
        {
            if (StatusRules.IsWound(status))
                Add(state, ChronicleKind.Wounded, resident, status.Id);
        }
    }
}
