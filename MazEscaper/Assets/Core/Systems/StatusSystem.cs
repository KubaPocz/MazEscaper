using System;

namespace Core
{
    /// <summary>
    /// Rola: nadawanie, upływ czasu i zdejmowanie statusów mieszkańców.
    /// Czas płynie wieczorem (EndOfDay), zanim wieczór nada nowe statusy. Dzięki temu status na N dni
    /// nadany rano działa od razu przez N dni, a nadany wieczorem przez N kolejnych dni (GDD 2.2).
    /// Zmienia: Resident.Statuses, Resident.ProtectedUntilDay, GameState.RecentStatusChanges, EventLog.
    /// Używane przez: EveningPhaseSystem, ActivityStatusSystem, przyszłe wydarzenia.
    /// </summary>
    public static class StatusSystem
    {
        // Zmienia stan: nadaje status, jeśli reguły pozwalają. Zwraca, czy nadano (albo odświeżono pozytywny).
        // targetId: stanowisko, którego status dotyczy (Wprawa). Czas z zakresem losuje state.Random; extraDays wydłuża go (Kąt do odpoczynku).
        public static bool Grant(GameState state, Resident resident, StatusDefinition definition, bool fromActivity,
            string targetId = null, int extraDays = 0)
        {
            if (!StatusRules.CanReceive(state, resident, definition, fromActivity))
                return false;

            int? duration = RollDuration(state, definition) + extraDays;
            ResidentStatus existing = StatusRules.Find(resident, definition.Id);
            if (existing != null)
            {
                // Tylko pozytywny może tu trafić: odświeżenie, bez skracania dłuższego czasu.
                if (existing.DaysLeft.HasValue && duration.HasValue)
                    existing.DaysLeft = Math.Max(existing.DaysLeft.Value, duration.Value);
                existing.TargetId = targetId;
                return true;
            }

            resident.Statuses.Add(new ResidentStatus(definition, duration, targetId));
            state.RecentStatusChanges.Add(new StatusChange(resident.Id, StatusChangeKind.Granted, definition, duration));
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: {definition.Name}.");
            ChronicleSystem.StatusGranted(state, resident, definition);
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

        // Zmienia stan: status przechodzi w cięższy (Zmęczenie -> Wyczerpanie). Bez okresu ochronnego
        // i bez sprawdzania limitu negatywnych: liczba statusów się nie zmienia. Zwraca, czy był stary.
        public static bool Escalate(GameState state, Resident resident, string fromStatusId, StatusDefinition to)
        {
            ResidentStatus from = StatusRules.Find(resident, fromStatusId);
            if (from == null || StatusRules.Has(resident, to.Id))
                return false;

            resident.Statuses.Remove(from);
            int? duration = RollDuration(state, to);
            resident.Statuses.Add(new ResidentStatus(to, duration));
            state.RecentStatusChanges.Add(new StatusChange(resident.Id, StatusChangeKind.Escalated, to, duration, from.Definition));
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: {from.Definition.Name} przechodzi w {to.Name}.");
            ChronicleSystem.StatusGranted(state, resident, to);
            return true;
        }

        // Zmienia stan: koniec dnia. Każdy status przetrwał kolejny dzień; te z czasem trwania tracą 1 dzień
        // i przy zerze znikają. Opieka (CaredToday) skraca rany szybciej; status wymagający opieki
        // bez niej stoi w miejscu i liczy dni bez opieki (próg śmierci sprawdza MortalitySystem).
        public static void EndOfDay(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                for (int i = resident.Statuses.Count - 1; i >= 0; i--)
                {
                    ResidentStatus status = resident.Statuses[i];
                    status.DaysActive++;
                    bool cared = status.CaredToday;
                    status.CaredToday = false;
                    if (LeadsOn(state, resident, status, cared))
                        continue;
                    if (!status.DaysLeft.HasValue)
                        continue;

                    if (status.Definition.RequiresCare)
                    {
                        if (!cared)
                        {
                            status.UntreatedDays++;
                            continue;
                        }
                        status.UntreatedDays = 0;
                    }

                    status.DaysLeft--;
                    if (cared)
                        status.DaysLeft -= status.Definition.CareShortensDays;
                    if (status.DaysLeft <= 0)
                        End(state, resident, status);
                }
            }
        }

        // Zmienia stan: wieczorem status z CausesStatusId daje szansę na inny (Pragnienie -> Choroba, GDD 5.8).
        // Nie jest to status z czynności (bez okresu ochronnego); limit statusów negatywnych obowiązuje.
        public static void RollCausedStatuses(GameState state)
        {
            foreach (Resident resident in state.Residents.ToArray())
            {
                foreach (ResidentStatus status in resident.Statuses.ToArray())
                {
                    StatusDefinition definition = status.Definition;
                    if (definition.CausesStatusId == null)
                        continue;
                    StatusDefinition caused = state.Content.FindStatus(definition.CausesStatusId);
                    if (caused != null && StatusRules.CanReceive(state, resident, caused, false)
                        && state.Random.Chance(definition.CausesChancePercent / 100f))
                        Grant(state, resident, caused, false);
                }
            }
        }

        // GDD 5.8: zaniedbany status prowadzi do cięższego. Leczony opieką (Ranny) liczy dni bez opieki w osadzie
        // (w labiryncie opieki nie ma, więc tam nie liczy) i przechodzi w nowy. Inny (Głód) liczy dni trwania
        // i dodaje nowy obok siebie, chyba że mieszkaniec już ma nowy albo to, w co nowy przechodzi;
        // ta konsekwencja nie podlega limitowi statusów negatywnych. Zwraca, czy status zniknął (przeszedł w nowy).
        private static bool LeadsOn(GameState state, Resident resident, ResidentStatus status, bool cared)
        {
            StatusDefinition definition = status.Definition;
            if (!definition.LeadsAfterDays.HasValue)
                return false;
            StatusDefinition next = state.Content.FindStatus(definition.LeadsToStatusId);
            if (next == null)
                return false;

            if (definition.IsCareable && !definition.RequiresCare)
            {
                if (cared)
                    status.UntreatedDays = 0;
                else if (!ExpeditionRules.IsAwayToday(state, resident.Id))
                    status.UntreatedDays++;
                return status.UntreatedDays >= definition.LeadsAfterDays.Value
                    && Escalate(state, resident, definition.Id, next);
            }

            if (status.DaysActive < definition.LeadsAfterDays.Value)
                return false;
            status.DaysActive = 0;
            if (StatusRules.Has(resident, next.Id) || (next.LeadsToStatusId != null && StatusRules.Has(resident, next.LeadsToStatusId)))
                return false;
            int? duration = RollDuration(state, next);
            resident.Statuses.Add(new ResidentStatus(next, duration));
            state.RecentStatusChanges.Add(new StatusChange(resident.Id, StatusChangeKind.Granted, next, duration));
            state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: {definition.Name} prowadzi do {next.Name}.");
            return false;
        }

        // Zmienia stan: wieczór z odpoczynkiem przybliża zdjęcie statusów zdejmowanych odpoczynkiem
        // i skraca statusy czasowe, które odpoczynek skraca (Przeziębienie).
        public static void CountRestDay(GameState state, Resident resident)
        {
            for (int i = resident.Statuses.Count - 1; i >= 0; i--)
            {
                ResidentStatus status = resident.Statuses[i];
                int shortens = status.Definition.RestShortensDays;
                if (shortens > 0 && status.DaysLeft.HasValue)
                {
                    status.DaysLeft -= shortens;
                    if (status.DaysLeft <= 0)
                    {
                        End(state, resident, status);
                        continue;
                    }
                }

                int? needed = SettlementUpgradeRules.RestDaysNeeded(state, status.Definition);
                if (!needed.HasValue)
                    continue;
                status.RestDays++;
                if (status.RestDays >= needed.Value)
                    End(state, resident, status);
            }
        }

        private static int? RollDuration(GameState state, StatusDefinition definition)
        {
            if (!definition.DurationDays.HasValue)
                return null;
            if (!definition.DurationMaxDays.HasValue)
                return definition.DurationDays.Value;
            return state.Random.NextInt(definition.DurationDays.Value, definition.DurationMaxDays.Value + 1);
        }

        private static void End(GameState state, Resident resident, ResidentStatus status)
        {
            resident.Statuses.Remove(status);
            StatusDefinition definition = status.Definition;
            state.RecentStatusChanges.Add(new StatusChange(resident.Id, StatusChangeKind.Ended, definition));
            if (definition.IsNegative && definition.GrantsProtection)
            {
                int until = state.CurrentDay + state.Config.ProtectionPeriodDays;
                if (until > resident.ProtectedUntilDay)
                    resident.ProtectedUntilDay = until;
            }
            // Koniec pozytywnego (Wypoczęty, Wprawa) widać przy mieszkańcu; w dzienniku byłby codziennym szumem.
            if (definition.IsNegative)
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{resident.Name}: koniec statusu {definition.Name}.");
        }
    }
}
