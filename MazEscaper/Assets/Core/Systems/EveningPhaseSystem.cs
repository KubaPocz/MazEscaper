using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: rozliczenie wieczoru: produkcja z planu dnia, zużycie, psucie, wpisy do logu.
    /// Kolejność (GDD 2.1, 4.7): produkcja, potem zużycie, potem psucie pozostałej żywności,
    /// potem statusy (GDD 5.6): losowanie ryzyka z dzisiejszej pracy, upływ dnia, Głód/Pragnienie wg racji,
    /// statusy z czynności; na końcu zapamiętanie planu dnia (Wprawa porównuje dwa kolejne dni).
    /// Wejście: GameState. Zmienia: Storehouse, EveningReport, EventLog, statusy mieszkańców (tylko ApplyPhase).
    /// Używane przez: PhaseSystem.
    /// </summary>
    public static class EveningPhaseSystem
    {
        // Czysta: niczego nie zmienia w magazynie ani w logu. Może ją wołać prognoza.
        public static EveningReport CalculateReport(GameState state)
        {
            GameConfig config = state.Config;
            ResourceStore food = state.Storehouse.Food;
            ResourceStore water = state.Storehouse.Water;

            int producedFood = ProductionRules.Produced(state, ResourceType.Food);
            int producedWater = ProductionRules.Produced(state, ResourceType.Water);
            int producedWood = ProductionRules.Produced(state, ResourceType.Wood);
            int producedStone = ProductionRules.Produced(state, ResourceType.Stone);
            int neededFood = ConsumptionRules.NeededFood(state);
            int neededWater = ConsumptionRules.NeededWater(state);

            int foodAfterProduction = ConsumptionRules.StockAfterProduction(food.CurrentAmount, producedFood, food.Capacity);
            int waterAfterProduction = ConsumptionRules.StockAfterProduction(water.CurrentAmount, producedWater, water.Capacity);

            int lostFood = food.CurrentAmount + producedFood - foodAfterProduction;
            int lostWater = water.CurrentAmount + producedWater - waterAfterProduction;

            int usedFood = Math.Min(neededFood, foodAfterProduction);
            int usedWater = Math.Min(neededWater, waterAfterProduction);

            int spoiledFood = ConsumptionRules.SpoiledFood(foodAfterProduction - usedFood, config);

            List<int> hungry = RationRules.Unfed(state, foodAfterProduction, ResourceType.Food);
            List<int> thirsty = RationRules.Unfed(state, waterAfterProduction, ResourceType.Water);

            return new EveningReport(neededFood, usedFood, spoiledFood, neededWater, usedWater,
                producedFood, producedWater, lostFood, lostWater, hungry, thirsty,
                producedWood, producedStone, Overflow(state.Storehouse.Wood, producedWood), Overflow(state.Storehouse.Stone, producedStone));
        }

        // Ile z produkcji nie zmieści się w magazynie.
        private static int Overflow(ResourceStore store, int produced)
        {
            return Math.Max(0, store.CurrentAmount + produced - store.Capacity);
        }

        // Zmienia stan: dodaje produkcję, zdejmuje zużycie i psucie, zapisuje raport, dopisuje wpisy do logu.
        public static void ApplyPhase(GameState state)
        {
            EveningReport report = CalculateReport(state);
            state.RecentStatusChanges.Clear();
            state.RecentStressChanges.Clear();

            state.Storehouse.Food.AddResource(report.ProducedFood);
            state.Storehouse.Water.AddResource(report.ProducedWater);
            state.Storehouse.Wood.AddResource(report.ProducedWood);
            state.Storehouse.Stone.AddResource(report.ProducedStone);

            state.Storehouse.Food.RemoveResource(report.UsedFood);
            state.Storehouse.Food.RemoveResource(report.SpoiledFood);
            state.Storehouse.Water.RemoveResource(report.UsedWater);

            state.EveningReport = report;
            WriteLog(state, report);
            PayActionCosts(state);
            WorkshopSystem.Evening(state);

            // Losowanie przed upływem czasu: dzisiejszy Wypoczęty jeszcze zmniejsza ryzyko.
            List<ActivityOutcome> outcomes = ActivityStatusSystem.Roll(state, report);
            // Opieka przed końcem dnia: oznacza, czyje rany dziś się goją; potem śmierć nieleczonych.
            CareSystem.Evening(state);
            StatusSystem.EndOfDay(state);
            MortalitySystem.Evening(state);
            ApplyRations(state, StatusIds.Hunger, report.HungryResidentIds);
            ApplyRations(state, StatusIds.Thirst, report.ThirstyResidentIds);
            StatusSystem.RollCausedStatuses(state);
            StressSystem.Evening(state, report);
            ActivityStatusSystem.Apply(state, outcomes);
            // Po racjach: ekipa jadła własne zapasy (racje osady zdjęły jej Głód), wyprawa nada go przy braku.
            ExpeditionSystem.Evening(state);
            SettlementEventSystem.Evening(state);
            // Po produkcji i stresie: ulepszenie skończone dziś działa od jutra.
            ConstructionSystem.Evening(state);
            GameEndSystem.Evening(state);

            state.PreviousAssignments.CopyFrom(state.Assignments);
        }

        // Czynności (np. Ognisko) zużywają surowiec za każdą przydzieloną kość.
        // Przydział sprawdza zapas (ActionRules.CanAffordOneMore), więc tu zawsze starcza.
        private static void PayActionCosts(GameState state)
        {
            foreach (ActionDefinition action in state.Content.Actions)
            {
                int cost = state.Assignments.DiceOn(action.Id) * action.CostPerDie;
                if (cost <= 0)
                    continue;
                int paid = state.Storehouse.Get(action.CostResource).RemoveResource(cost);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"{action.Name}: zuzyto {paid} {ResourceWords.Genitive(action.CostResource)}.");
            }
        }

        // Najedzony traci status (GDD 5.8: znika po posiłku), niedożywiony go dostaje.
        // To nie jest status z czynności, więc okres ochronny go nie blokuje; limit 2 negatywnych tak.
        private static void ApplyRations(GameState state, string statusId, IReadOnlyList<int> unfedIds)
        {
            StatusDefinition status = state.Content.FindStatus(statusId);
            if (status == null)
                return;

            foreach (Resident resident in state.Residents)
            {
                // Ekipa poza osadą: tu tylko zdjęcie statusu (zjadła zapasy wyprawy); brak zapasów rozlicza wyprawa.
                bool unfed = false;
                foreach (int id in unfedIds)
                {
                    if (id == resident.Id)
                        unfed = true;
                }

                if (unfed)
                    StatusSystem.Grant(state, resident, status, false);
                else
                    StatusSystem.Remove(state, resident, statusId);
            }
        }

        private static void WriteLog(GameState state, EveningReport report)
        {
            EventLog log = state.EventLog;
            int day = state.CurrentDay;
            Phase phase = state.Phase;

            if (report.ProducedFood > 0 || report.ProducedWater > 0)
                log.Add(day, phase, $"Wyprodukowano {report.ProducedFood} zywnosci i {report.ProducedWater} wody.");

            if (report.ProducedWood > 0 || report.ProducedStone > 0)
                log.Add(day, phase, $"Wyprodukowano {report.ProducedWood} drewna i {report.ProducedStone} kamienia.");

            if (report.LostFood > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostFood} zywnosci.");
            if (report.LostWater > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostWater} wody.");
            if (report.LostWood > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostWood} drewna.");
            if (report.LostStone > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostStone} kamienia.");

            log.Add(day, phase, $"Zuzyto {report.UsedFood} zywnosci i {report.UsedWater} wody.");

            if (report.SpoiledFood > 0)
                log.Add(day, phase, $"Zepsulo sie {report.SpoiledFood} zywnosci.");

            if (report.MissingFood > 0)
                log.Add(day, phase, $"Brakuje {report.MissingFood} zywnosci.");
            if (report.MissingWater > 0)
                log.Add(day, phase, $"Brakuje {report.MissingWater} wody.");
        }
    }
}