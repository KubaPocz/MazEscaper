using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kto dostaje pełną dzienną dawkę przy niedoborze (GDD 4.5).
    /// Kolejność: najpierw mieszkańcy z "je pierwszy", potem reszta, w obu grupach w kolejności listy.
    /// Dawka jest cała albo żadna: kto się nie mieści, zostaje głodny, a następni w kolejce mogą
    /// jeszcze zjeść, jeśli ich dawka jest mniejsza (np. Skromny). Resztka i tak jest zjadana
    /// (zasób schodzi do zera), ale nikogo nie syci.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, ToggleEatFirstCommand, widoki.
    /// </summary>
    public static class RationRules
    {
        public static List<Resident> FeedingOrder(GameState state)
        {
            var order = new List<Resident>();
            foreach (Resident resident in state.Residents)
            {
                if (resident.EatsFirst)
                    order.Add(resident);
            }
            foreach (Resident resident in state.Residents)
            {
                if (!resident.EatsFirst)
                    order.Add(resident);
            }
            return order;
        }

        // Id mieszkańców, dla których nie starczy pełnej dawki z dostępnego zapasu.
        public static List<int> Unfed(GameState state, int available, int perResident)
        {
            var unfed = new List<int>();
            int remaining = available;
            foreach (Resident resident in FeedingOrder(state))
            {
                int need = ConsumptionRules.Need(resident, perResident);
                if (need <= remaining)
                    remaining -= need;
                else
                    unfed.Add(resident.Id);
            }
            return unfed;
        }

        // Przełącznik jest decyzją dnia, tak jak przydział PA.
        public static bool CanToggleEatFirst(GameState state, int residentId)
        {
            return state.Phase == Phase.Day && AssignmentRules.FindResident(state, residentId) != null;
        }
    }
}
