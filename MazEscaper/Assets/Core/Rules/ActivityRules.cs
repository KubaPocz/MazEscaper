using System;

namespace Core
{
    /// <summary>
    /// Rola: reguły statusów z czynności (GDD 5.6, 5.8) liczone z planu dnia.
    /// - ryzyko: RiskChancePerDie za każdą kość na stanowisku z ryzykiem, zmieniane przez statusy (Wypoczęty);
    /// - dzień wolny: kość na odpoczynku zajmuje cały dzień (reszta kości przepada, pilnuje AssignmentRules);
    /// - dzień pracy: choć jedna kość na stanowisku lub czynności albo dzień na wyprawie;
    /// - Wypoczęty: dzień wolny i pełna dawka jedzenia i wody;
    /// - Wprawa: co najmniej SkillMinDice kości na to samo stanowisko dziś i wczoraj.
    /// Te same reguły służą wieczorowi (ActivityStatusSystem) i podpowiedzi na ekranie (ForecastTonight).
    /// Zmienia: nic (czyste funkcje). Używane przez: ActivityStatusSystem, widoki (ostrzeżenia).
    /// </summary>
    public static class ActivityRules
    {
        public static bool IsDayOff(GameState state, int residentId)
        {
            return state.Assignments.DiceCount(residentId, AssignmentPlan.RestId) > 0;
        }

        // Dzień w Warsztacie: też cały dzień, ale spokojny. Zdejmuje Zmęczenie i nie liczy się jako dzień pracy.
        public static bool IsCraftDay(GameState state, int residentId)
        {
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Workshop && state.Assignments.DiceCount(residentId, action.Id) > 0)
                    return true;
            }
            return false;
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

        public static bool IsWorkDay(GameState state, Resident resident)
        {
            return ExpeditionRules.IsAwayToday(state, resident.Id)
                || (!IsDayOff(state, resident.Id) && !IsCraftDay(state, resident.Id) && state.Assignments.DiceUsedBy(resident.Id) > 0);
        }

        public static bool QualifiesForRested(GameState state, Resident resident, EveningReport report)
        {
            return IsDayOff(state, resident.Id)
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

        // Licznik dni pracy po dzisiejszym wieczorze: zeruje go tylko dzień wolny. Dzień bez przydziału
        // ani nie męczy, ani nie jest odpoczynkiem.
        public static int WorkStreakAfterToday(Resident resident, bool worked, bool dayOff)
        {
            if (dayOff)
                return 0;
            return worked ? resident.ConsecutiveWorkDays + 1 : resident.ConsecutiveWorkDays;
        }

        // Czy Zmęczenie przechodzi w Wyczerpanie. fatigueDaysActive: ile dni trwa po dzisiejszym upływie czasu.
        public static bool ExhaustionDue(GameConfig config, int fatigueDaysActive, bool dayOff)
        {
            return !dayOff && fatigueDaysActive >= config.ExhaustionDaysThreshold;
        }

        // Co pewnego stanie się dziś wieczorem z planu dnia (bez losowania). Liczone przed upływem czasu,
        // więc dni trwania i dni odpoczynku są przesuwane o dzisiejszy wieczór.
        public static System.Collections.Generic.List<StatusForecast> ForecastTonight(GameState state, Resident resident)
        {
            var result = new System.Collections.Generic.List<StatusForecast>();
            GameContent content = state.Content;
            bool dayOff = IsDayOff(state, resident.Id);

            if (dayOff)
            {
                foreach (ResidentStatus status in resident.Statuses)
                {
                    int? needed = SettlementUpgradeRules.RestDaysNeeded(state, status.Definition);
                    if (needed.HasValue && status.RestDays + 1 >= needed.Value)
                        result.Add(new StatusForecast(status.Definition, removes: true));
                    // Skracany odpoczynkiem: znika dziś dzięki odpoczynkowi (a nie i tak, bo mija czas).
                    int shortens = status.Definition.RestShortensDays;
                    if (shortens > 0 && status.DaysLeft.HasValue && status.DaysLeft - 1 > 0 && status.DaysLeft - 1 - shortens <= 0)
                        result.Add(new StatusForecast(status.Definition, removes: true));
                }
            }

            ResidentStatus fatigue = StatusRules.Find(resident, StatusIds.Fatigue);
            bool crafting = IsCraftDay(state, resident.Id);
            if (crafting && fatigue != null)
                result.Add(new StatusForecast(fatigue.Definition, removes: true));
            StatusDefinition exhaustion = content.FindStatus(StatusIds.Exhaustion);
            if (fatigue != null && !crafting && exhaustion != null && ExhaustionDue(state.Config, fatigue.DaysActive + 1, dayOff))
                result.Add(new StatusForecast(exhaustion));
            else
            {
                StatusDefinition fatigueDefinition = content.FindStatus(StatusIds.Fatigue);
                if (fatigue == null && fatigueDefinition != null
                    && WorkStreakAfterToday(resident, IsWorkDay(state, resident), dayOff) >= state.Config.FatigueWorkDaysThreshold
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
