namespace Core
{
    /// <summary>
    /// Rola: nadawanie, upływ czasu i zdejmowanie statusów mieszkańców.
    /// Czas płynie wieczorem (EndOfDay), zanim wieczór nada nowe statusy. Dzięki temu status na N dni
    /// nadany rano działa od razu przez N dni, a nadany wieczorem przez N kolejnych dni (GDD 2.2).
    /// Zmienia: Resident.Statuses, Resident.ProtectedUntilDay, EventLog.
    /// Używane przez: EveningPhaseSystem, przyszłe systemy wydarzeń i czynności.
    /// </summary>
    public static class StatusSystem
    {
        // Zmienia stan: nadaje status, jeśli reguły pozwalają. Zwraca, czy nadano (albo odświeżono pozytywny).
        public static bool Grant(GameState state, Resident resident, StatusDefinition definition, bool fromActivity)
        {
            if (!StatusRules.CanReceive(state, resident, definition, fromActivity))
                return false;

            ResidentStatus existing = StatusRules.Find(resident, definition.Id);
            if (existing != null)
            {
                // Tylko pozytywny może tu trafić: odświeżenie, bez skracania dłuższego czasu.
                if (existing.DaysLeft.HasValue && definition.DurationDays.HasValue)
                    existing.DaysLeft = System.Math.Max(existing.DaysLeft.Value, definition.DurationDays.Value);
                return true;
            }

            resident.Statuses.Add(new ResidentStatus(definition, definition.DurationDays));
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: {definition.Name}.");
            return true;
        }

        // Zmienia stan: zdejmuje status (np. Głód po posiłku). Zwraca, czy był.
        public static bool Remove(GameState state, Resident resident, string statusId)
        {
            ResidentStatus status = StatusRules.Find(resident, statusId);
            if (status == null)
                return false;
            End(state, resident, status);
            return true;
        }

        // Zmienia stan: koniec dnia, statusy z czasem trwania tracą 1 dzień, te z zerem znikają.
        public static void EndOfDay(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                for (int i = resident.Statuses.Count - 1; i >= 0; i--)
                {
                    ResidentStatus status = resident.Statuses[i];
                    if (!status.DaysLeft.HasValue)
                        continue;
                    status.DaysLeft--;
                    if (status.DaysLeft <= 0)
                        End(state, resident, status);
                }
            }
        }

        private static void End(GameState state, Resident resident, ResidentStatus status)
        {
            resident.Statuses.Remove(status);
            StatusDefinition definition = status.Definition;
            if (definition.IsNegative && definition.GrantsProtection)
            {
                int until = state.CurrentDay + state.Config.ProtectionPeriodDays;
                if (until > resident.ProtectedUntilDay)
                    resident.ProtectedUntilDay = until;
            }
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: koniec statusu {definition.Name}.");
        }
    }
}
