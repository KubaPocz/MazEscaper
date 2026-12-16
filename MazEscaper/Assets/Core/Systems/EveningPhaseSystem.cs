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
                producedFood, producedWater, lostFood, lostWater, hungry, thirsty);
        }

        // Zmienia stan: dodaje produkcję, zdejmuje zużycie i psucie, zapisuje raport, dopisuje wpisy do logu.
        // Produkcja dotyczy na razie tylko żywności i wody (jedyne stanowiska w prototypie).
        public static void ApplyPhase(GameState state)
        {
            EveningReport report = CalculateReport(state);
            state.RecentStatusChanges.Clear();

            state.Storehouse.Food.AddResource(report.ProducedFood);
            state.Storehouse.Water.AddResource(report.ProducedWater);

            state.Storehouse.Food.RemoveResource(report.UsedFood);
            state.Storehouse.Food.RemoveResource(report.SpoiledFood);
            state.Storehouse.Water.RemoveResource(report.UsedWater);

            state.EveningReport = report;
            WriteLog(state, report);
            PayActionCosts(state);

            // Losowanie przed upływem czasu: dzisiejszy Wypoczęty jeszcze zmniejsza ryzyko.
            List<ActivityOutcome> outcomes = ActivityStatusSystem.Roll(state, report);
            // Opieka przed końcem dnia: oznacza, czyje rany dziś się goją; potem śmierć nieleczonych.
            CareSystem.Evening(state);
            StatusSystem.EndOfDay(state);
            int fallenBefore = state.Fallen.Count;
            MortalitySystem.Evening(state);
            ApplyRations(state, StatusIds.Hunger, report.HungryResidentIds);
            ApplyRations(state, StatusIds.Thirst, report.ThirstyResidentIds);
            StatusSystem.RollCausedStatuses(state);
            MoraleSystem.Evening(state, report, state.Fallen.Count > fallenBefore);
            ActivityStatusSystem.Apply(state, outcomes);
            // Po racjach: ekipa jadła własne zapasy (racje osady zdjęły jej Głód), wyprawa nada go przy braku.
            ExpeditionSystem.Evening(state);
            SettlementEventSystem.Evening(state);
            GameEndSystem.Evening(state);

            state.PreviousAssignments.CopyFrom(state.Assignments);
        }

        // Czynności (np. Ognisko) zużywają surowiec za każdy przydzielony punkt.
        // Przydział sprawdza zapas (ActionRules.CanAffordOneMore), więc tu zawsze starcza.
        private static void PayActionCosts(GameState state)
        {
            foreach (ActionDefinition action in state.Content.Actions)
            {
                int points = state.Assignments.PointsOn(action.Id);
                int cost = points * action.CostPerPoint;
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

            if (report.LostFood > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostFood} zywnosci.");
            if (report.LostWater > 0)
                log.Add(day, phase, $"Magazyn pelny: przepadlo {report.LostWater} wody.");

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