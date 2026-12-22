using System;

namespace Core
{
    /// <summary>
    /// Rola: reguły statusów z czynności (GDD 5.6, 5.8) liczone z planu dnia.
    /// - ryzyko: RiskChancePerDie za każdą kość na stanowisku z ryzykiem, zmieniane przez statusy (Wypoczęty);
    /// - dzień pełnej pracy: wszystkie dzisiejsze kości na stanowiskach i czynnościach, zero odpoczynku;
    /// - Wypoczęty: kość na odpoczynku i pełna dawka jedzenia i wody;
    /// - Wprawa: co najmniej SkillMinDice kości na to samo stanowisko dziś i wczoraj.
    /// Te same reguły służą wieczorowi (ActivityStatusSystem) i podpowiedzi na ekranie (ForecastTonight).
    /// Zmienia: nic (czyste funkcje). Używane przez: ActivityStatusSystem, widoki (ostrzeżenia).
    /// </summary>
    public static class ActivityRules
    {
        public static int RestDice(GameState state, int residentId)
        {
            return state.Assignments.DiceCount(residentId, AssignmentPlan.RestId);
        }

        // Szansa (0..1) na status ryzyka stanowiska przy dzisiejszych kościach mieszkańca na nim.
        public static float RiskChance(GameState state, Resident resident, PositionDefinition position)
        {
            if (position.RiskStatusId == null)
                return 0f;
            int dice = state.Assignments.DiceCount(resident.Id, position.Id);
            float chance = dice * state.Config.RiskChancePerDie;
            chance *= (100 + StatusRules.NegativeChancePercent(resident)) / 100f;
            return Math.Max(0f, Math.Min(1f, chance));
        }

        public static bool IsFullWorkDay(GameState state, Resident resident)
        {
            int available = AssignmentRules.AvailableDice(state, resident);
            return available > 0
                && RestDice(state, resident.Id) == 0
                && state.Assignments.DiceUsedBy(resident.Id) >= available;
        }

        public static bool QualifiesForRested(GameState state, Resident resident, EveningReport report)
        {
            return RestDice(state, resident.Id) > 0
                && !Contains(report.HungryResidentIds, resident.Id)
                && !Contains(report.ThirstyResidentIds, resident.Id);
        }

        // Stanowisko, na którym mieszkaniec zdobywa Wprawę, albo null.
        public static string SkillPositionId(GameState state, Resident resident)
        {
            int min = state.Config.SkillMinDice;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (state.Assignments.DiceCount(resident.Id, position.Id) >= min
                    && state.PreviousAssignments.DiceCount(resident.Id, position.Id) >= min)
                    return position.Id;
            }
            return null;
        }

        // Licznik dni pełnej pracy po dzisiejszym wieczorze (każdy inny dzień go zeruje).
        public static int WorkStreakAfterToday(Resident resident, bool fullWorkDay)
        {
            return fullWorkDay ? resident.ConsecutiveWorkDays + 1 : 0;
        }

        // Czy Zmęczenie przechodzi w Wyczerpanie. fatigueDaysActive: ile dni trwa po dzisiejszym upływie czasu.
        public static bool ExhaustionDue(GameConfig config, int fatigueDaysActive, int restDice)
        {
            return restDice == 0 && fatigueDaysActive >= config.ExhaustionDaysThreshold;
        }

        // Co pewnego stanie się dziś wieczorem z plany dnia (bez losowania). Liczone przed upływem czasu,
        // więc dni trwania i dni odpoczynku są przesuwane o dzisiejszy wieczór.
        public static System.Collections.Generic.List<StatusForecast> ForecastTonight(GameState state, Resident resident)
        {
            var result = new System.Collections.Generic.List<StatusForecast>();
            GameContent content = state.Content;
            int rest = RestDice(state, resident.Id);

            if (rest > 0)
            {
                foreach (ResidentStatus status in resident.Statuses)
                {
                    int? needed = status.Definition.RestDaysToRemove;
                    if (needed.HasValue && status.RestDays + 1 >= needed.Value)
                        result.Add(new StatusForecast(status.Definition, removes: true));
                    // Skracany odpoczynkiem: znika dziś dzięki odpoczynkowi (a nie i tak, bo mija czas).
                    int shortens = status.Definition.RestShortensDays;
                    if (shortens > 0 && status.DaysLeft.HasValue && status.DaysLeft - 1 > 0 && status.DaysLeft - 1 - shortens <= 0)
                        result.Add(new StatusForecast(status.Definition, removes: true));
                }
            }

            ResidentStatus fatigue = StatusRules.Find(resident, StatusIds.Fatigue);
            StatusDefinition exhaustion = content.FindStatus(StatusIds.Exhaustion);
            if (fatigue != null && exhaustion != null && ExhaustionDue(state.Config, fatigue.DaysActive + 1, rest))
                result.Add(new StatusForecast(exhaustion));
            else
            {
                StatusDefinition fatigueDefinition = content.FindStatus(StatusIds.Fatigue);
                bool fullWorkDay = IsFullWorkDay(state, resident);
                if (fatigue == null && fatigueDefinition != null
                    && WorkStreakAfterToday(resident, fullWorkDay) >= state.Config.FatigueWorkDaysThreshold
                    && StatusRules.CanReceive(state, resident, fatigueDefinition, true))
                    result.Add(new StatusForecast(fatigueDefinition));
            }

            StatusDefinition rested = content.FindStatus(StatusIds.Rested);
            if (rested != null && QualifiesForRested(state, resident, EveningPhaseSystem.CalculateReport(state)))
                result.Add(new StatusForecast(rested));

            StatusDefinition skill = content.FindStatus(StatusIds.Skill);
            string skillPosition = SkillPositionId(state, resident);
            if (skill != null && skillPosition != null)
                result.Add(new StatusForecast(skill, skillPosition));

            return result;
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<int> ids, int id)
        {
            foreach (int value in ids)
            {
                if (value == id)
                    return true;
            }
            return false;
        }
    }
}
