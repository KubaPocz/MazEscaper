using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kto potrzebuje opieki (GDD 4.6, 5.8). Pacjent to mieszkaniec w osadzie z raną (status leczony opieką).
    /// Kolejność opieki: najpierw ci, którym grozi śmierć (wymagający opieki, najdłużej bez niej), potem reszta.
    /// Używane przez: ActionRules (dostępność i limit opieki), CareSystem, UI.
    /// </summary>
    public static class CareRules
    {
        public static ResidentStatus CareableStatus(Resident resident)
        {
            ResidentStatus best = null;
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (!status.Definition.IsCareable)
                    continue;
                if (best == null || (status.Definition.RequiresCare && !best.Definition.RequiresCare))
                    best = status;
            }
            return best;
        }

        public static bool IsPatient(Resident resident)
        {
            return CareableStatus(resident) != null;
        }

        public static List<Resident> Patients(GameState state)
        {
            var patients = new List<Resident>();
            foreach (Resident resident in ExpeditionRules.AtHome(state, 0))
            {
                if (IsPatient(resident))
                    patients.Add(resident);
            }
            patients.Sort((a, b) => Urgency(b).CompareTo(Urgency(a)) != 0
                ? Urgency(b).CompareTo(Urgency(a))
                : a.Id.CompareTo(b.Id));
            return patients;
        }

        // Ile pacjentów dostanie dziś opiekę przy obecnym przydziale.
        public static int CaredCount(GameState state, ActionDefinition care)
        {
            int slots = state.Assignments.DiceOn(care.Id) / state.Config.CareDicePerPatient;
            return System.Math.Min(slots, Patients(state).Count);
        }

        public static ActionDefinition CareAction(GameContent content)
        {
            foreach (ActionDefinition action in content.Actions)
            {
                if (action.Kind == ActionKind.Care)
                    return action;
            }
            return null;
        }

        private static int Urgency(Resident resident)
        {
            ResidentStatus status = CareableStatus(resident);
            return status.Definition.RequiresCare ? 1000 + status.UntreatedDays : 0;
        }
    }
}
