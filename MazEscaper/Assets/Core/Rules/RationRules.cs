using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kto dostaje pełną dzienną dawkę przy niedoborze (GDD 4.5).
    /// Gracz zaznacza "Je" tylko przy niedoborze i tylko tyle osób, ile da się w pełni wyżywić i napoić
    /// z zapasu po dzisiejszej produkcji. Wieczorem najpierw jedzą zaznaczeni, potem reszta w kolejności listy.
    /// Dawka jest cała albo żadna: kto się nie mieści, zostaje głodny, a następni w kolejce mogą
    /// jeszcze zjeść, jeśli ich dawka jest mniejsza (np. Skromny). Resztka i tak jest zjadana
    /// (zasób schodzi do zera), ale nikogo nie syci.
    /// Zmienia: nic (czyste funkcje). Używane przez: EveningPhaseSystem, ToggleRationCommand, widoki.
    /// </summary>
    public static class RationRules
    {
        // Zapas, z którego wieczorem się je i pije: obecny + dzisiejsza produkcja (z limitem magazynu).
        public static int AvailableFood(GameState state)
        {
            ResourceStore food = state.Storehouse.Food;
            return ConsumptionRules.StockAfterProduction(food.CurrentAmount,
                ProductionRules.Produced(state, ResourceType.Food), food.Capacity);
        }

        public static int AvailableWater(GameState state)
        {
            ResourceStore water = state.Storehouse.Water;
            return ConsumptionRules.StockAfterProduction(water.CurrentAmount,
                ProductionRules.Produced(state, ResourceType.Water), water.Capacity);
        }

        // Czy dziś wieczorem ktoś zostanie bez pełnej dawki jedzenia albo wody.
        public static bool IsShortage(GameState state)
        {
            return AvailableFood(state) < ConsumptionRules.NeededFood(state)
                || AvailableWater(state) < ConsumptionRules.NeededWater(state);
        }

        public static List<Resident> FeedingOrder(GameState state)
        {
            // Tylko obecni w osadzie: ekipa na wyprawie je własne zapasy.
            List<Resident> atHome = ExpeditionRules.AtHome(state);
            var order = new List<Resident>();
            foreach (Resident resident in atHome)
            {
                if (resident.RationReserved)
                    order.Add(resident);
            }
            foreach (Resident resident in atHome)
            {
                if (!resident.RationReserved)
                    order.Add(resident);
            }
            return order;
        }

        // Id mieszkańców, dla których nie starczy pełnej dawki z dostępnego zapasu.
        public static List<int> Unfed(GameState state, int available, ResourceType resource)
        {
            var unfed = new List<int>();
            int remaining = available;
            foreach (Resident resident in FeedingOrder(state))
            {
                int need = ConsumptionRules.Need(state, resident, resource);
                if (need <= remaining)
                    remaining -= need;
                else
                    unfed.Add(resident.Id);
            }
            return unfed;
        }

        public static int ReservedCount(GameState state)
        {
            int count = 0;
            foreach (Resident resident in state.Residents)
            {
                if (resident.RationReserved)
                    count++;
            }
            return count;
        }

        // Czy da się dołożyć tę osobę do zaznaczonych: wszyscy zaznaczeni muszą dostać pełną dawkę
        // i jedzenia, i wody.
        public static bool CanReserve(GameState state, int residentId)
        {
            if (state.Phase != Phase.Day || !IsShortage(state))
                return false;
            Resident candidate = AssignmentRules.FindResident(state, residentId);
            if (candidate == null || candidate.RationReserved)
                return false;

            int food = ConsumptionRules.Need(state, candidate, ResourceType.Food);
            int water = ConsumptionRules.Need(state, candidate, ResourceType.Water);
            foreach (Resident resident in state.Residents)
            {
                if (!resident.RationReserved)
                    continue;
                food += ConsumptionRules.Need(state, resident, ResourceType.Food);
                water += ConsumptionRules.Need(state, resident, ResourceType.Water);
            }
            return food <= AvailableFood(state) && water <= AvailableWater(state);
        }

        // Zaznaczenie wolno zdjąć zawsze w fazie Dzień; dodać tylko w limicie (CanReserve).
        public static bool CanToggleRation(GameState state, int residentId)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident == null || state.Phase != Phase.Day || ExpeditionRules.IsAwayToday(state, residentId))
                return false;
            return resident.RationReserved || CanReserve(state, residentId);
        }

        // Zmienia stan: nowy dzień zaczyna się bez wyboru racji (to decyzja dnia, nie trwałe ustawienie).
        public static void ClearReservations(GameState state)
        {
            foreach (Resident resident in state.Residents)
                resident.RationReserved = false;
        }
    }
}
