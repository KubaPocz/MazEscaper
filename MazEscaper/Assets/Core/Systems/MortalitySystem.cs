namespace Core
{
    /// <summary>
    /// Rola: śmierć mieszkańców (GDD 5.8, 5.9). Status wymagający opieki (Ciężko ranny), który przez
    /// UntreatedDeathDays dni z rzędu nie dostał opieki, zabija. Śmierć: mieszkaniec znika z osady,
    /// trafia do listy poległych, a stres każdego z pozostałych rośnie o StressFromCompanionDeath (bez przyjaźni).
    /// Zmienia: GameState.Residents, Fallen, EventLog, przez StressSystem stres.
    /// Używane przez: EveningPhaseSystem po końcu dnia statusów.
    /// </summary>
    public static class MortalitySystem
    {
        public static void Evening(GameState state)
        {
            foreach (Resident resident in state.Residents.ToArray())
            {
                foreach (ResidentStatus status in resident.Statuses)
                {
                    if (status.Definition.RequiresCare && status.UntreatedDays >= state.Config.UntreatedDeathDays)
                    {
                        Kill(state, resident, $"{status.Definition.Name}, {status.UntreatedDays} dni bez opieki");
                        break;
                    }
                }
            }
        }

        public static void Kill(GameState state, Resident resident, string cause)
        {
            if (!state.Residents.Remove(resident))
                return;
            state.Fallen.Add(new FallenResident(resident.Id, resident.Name, state.CurrentDay, cause));
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Nie żyje {resident.Name} ({cause}).");
            ChronicleSystem.Add(state, ChronicleKind.Died, resident, cause);
            foreach (Resident survivor in state.Residents)
                StressSystem.Apply(state, survivor, StressReason.CompanionDeath, state.Config.StressFromCompanionDeath);
        }
    }
}
