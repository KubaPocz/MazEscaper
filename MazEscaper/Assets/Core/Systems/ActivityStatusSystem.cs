using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: statusy z czynności dnia (GDD 5.6, 5.8): Oparzenie i inne ryzyka stanowisk, Zmęczenie,
    /// Wyczerpanie, Wypoczęty, Wprawa, zdejmowanie statusów odpoczynkiem.
    /// Dwa kroki wieczoru: Roll (przed upływem czasu, losuje ryzyko) i Apply (po upływie czasu, nadaje).
    /// Zmienia: tylko Apply (statusy, Resident.ConsecutiveWorkDays, EventLog). Roll zużywa losowania.
    /// Używane przez: EveningPhaseSystem.
    /// </summary>
    public static class ActivityStatusSystem
    {
        // Losuje ryzyka i zbiera fakty o dniu. Kolejność losowań: mieszkańcy, potem stanowiska (stała dla seeda).
        public static List<ActivityOutcome> Roll(GameState state, EveningReport report)
        {
            var outcomes = new List<ActivityOutcome>();
            foreach (Resident resident in state.Residents)
            {
                var risks = new List<string>();
                foreach (PositionDefinition position in state.Content.Positions)
                {
                    float chance = ActivityRules.RiskChance(state, resident, position);
                    if (chance > 0f && state.Random.Chance(chance))
                        risks.Add(position.RiskStatusId);
                }

                outcomes.Add(new ActivityOutcome(
                    resident.Id,
                    ActivityRules.IsDayOff(state, resident.Id),
                    ActivityRules.IsWorkDay(state, resident),
                    ActivityRules.QualifiesForRested(state, resident, report),
                    ActivityRules.SkillPositionId(state, resident),
                    risks,
                    ActivityRules.IsCraftDay(state, resident.Id)));
            }
            return outcomes;
        }

        // Zmienia stan. Kolejność dla mieszkańca: odpoczynek zdejmuje statusy, ryzyka, Zmęczenie,
        // przejście w Wyczerpanie, na końcu statusy pozytywne.
        public static void Apply(GameState state, IReadOnlyList<ActivityOutcome> outcomes)
        {
            GameContent content = state.Content;
            foreach (ActivityOutcome outcome in outcomes)
            {
                Resident resident = AssignmentRules.FindResident(state, outcome.ResidentId);
                if (resident == null)
                    continue;

                if (outcome.DayOff)
                    StatusSystem.CountRestDay(state, resident);
                if (outcome.Crafted)
                    StatusSystem.Remove(state, resident, StatusIds.Fatigue);

                foreach (string statusId in outcome.RiskStatusIds)
                    GrantIfDefined(state, resident, content.FindStatus(statusId), true);

                ApplyFatigue(state, resident, outcome);

                if (outcome.Rested)
                    GrantIfDefined(state, resident, content.FindStatus(StatusIds.Rested), false, extraDays: SettlementUpgradeRules.RestedExtraDays(state));
                if (outcome.SkillPositionId != null)
                    GrantIfDefined(state, resident, content.FindStatus(StatusIds.Skill), false, outcome.SkillPositionId);
            }
        }

        // Licznik dni pracy rośnie aż do dnia wolnego (GDD 5.8). Zmęczenie bez dnia wolnego przez ExhaustionDaysThreshold dni przechodzi w Wyczerpanie.
        private static void ApplyFatigue(GameState state, Resident resident, ActivityOutcome outcome)
        {
            resident.ConsecutiveWorkDays = ActivityRules.WorkStreakAfterToday(resident, outcome.Worked, outcome.DayOff);

            ResidentStatus fatigue = StatusRules.Find(resident, StatusIds.Fatigue);
            if (fatigue != null && ActivityRules.ExhaustionDue(state.Config, fatigue.DaysActive, outcome.DayOff))
            {
                StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
                if (exhaustion != null)
                    StatusSystem.Escalate(state, resident, StatusIds.Fatigue, exhaustion);
                return;
            }

            if (resident.ConsecutiveWorkDays >= state.Config.FatigueWorkDaysThreshold
                && GrantIfDefined(state, resident, state.Content.FindStatus(StatusIds.Fatigue), true))
                resident.ConsecutiveWorkDays = 0;
        }

        private static bool GrantIfDefined(GameState state, Resident resident, StatusDefinition definition,
            bool fromActivity, string targetId = null, int extraDays = 0)
        {
            return definition != null && StatusSystem.Grant(state, resident, definition, fromActivity, targetId, extraDays);
        }
    }
}
