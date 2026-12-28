namespace Core
{
    /// <summary>
    /// Rola: wieczorna opieka nad rannymi (GDD 4.6, 5.8). Punkty przydzielone do opieki obejmują pacjentów
    /// w kolejności CareRules.Patients (po CareDicePerPatient na osobę). Pacjent z opieką ma ranę oznaczoną
    /// CaredToday (upływ liczy StatusSystem.EndOfDay); wymagający opieki (Ciężko ranny) zużywa też 1 lek,
    /// jeśli jest w magazynie, co skraca leczenie o dodatkowy dzień.
    /// Zmienia: ResidentStatus.CaredToday/DaysLeft, Storehouse (leki), EventLog.
    /// Używane przez: EveningPhaseSystem przed końcem dnia statusów.
    /// </summary>
    public static class CareSystem
    {
        public static void Evening(GameState state)
        {
            ActionDefinition care = CareRules.CareAction(state.Content);
            if (care == null)
                return;

            int cared = CareRules.CaredCount(state, care);
            var patients = CareRules.Patients(state);
            for (int i = 0; i < cared; i++)
            {
                Resident patient = patients[i];
                ResidentStatus wound = CareRules.CareableStatus(patient);
                wound.CaredToday = true;
                string text = $"{patient.Name}: opieka ({wound.Definition.Name})";

                if (wound.Definition.RequiresCare && state.Storehouse.Get(ResourceType.Medicine).RemoveResource(1) == 1)
                {
                    wound.DaysLeft--;
                    text += ", zuzyto 1 lek";
                }
                state.EventLog.Add(state.CurrentDay, state.Phase, text + ".");
            }
        }
    }
}
