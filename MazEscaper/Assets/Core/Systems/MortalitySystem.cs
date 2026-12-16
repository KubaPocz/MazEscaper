using System;

namespace Core
{
    /// <summary>
    /// Rola: śmierć mieszkańców (GDD 5.8, 5.9). Status wymagający opieki (Ciężko ranny), który przez
    /// UntreatedDeathDays dni z rzędu nie dostał opieki, zabija. Śmierć: mieszkaniec znika z osady,
    /// trafia do listy poległych, morale spada o MoraleLossOnCompanionDeath (najprostsza wersja, bez przyjaźni).
    /// Zmienia: GameState.Residents, Fallen, Morale, EventLog.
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
            int before = state.Morale;
            state.Morale = Math.Max(state.Config.MinMorale, state.Morale - state.Config.MoraleLossOnCompanionDeath);
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Nie zyje {resident.Name} ({cause}). Morale {before} -> {state.Morale}.");
            FearSystem.Roll(state, state.Residents, state.Config.FearOnCompanionDeathPercent);
        }
    }
}
