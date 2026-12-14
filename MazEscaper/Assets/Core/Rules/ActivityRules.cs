using System;

namespace Core
{
    /// <summary>
    /// Rola: reguły statusów z czynności (GDD 5.6, 5.8) liczone z planu dnia.
    /// - ryzyko: RiskChancePerPoint za każdy punkt na stanowisku z ryzykiem, zmieniane przez statusy (Wypoczęty);
    /// - dzień pełnej pracy: wszystkie dostępne PA na stanowiskach, zero odpoczynku;
    /// - Wypoczęty: punkt odpoczynku i pełna dawka jedzenia i wody;
    /// - Wprawa: co najmniej SkillMinPoints na to samo stanowisko dziś i wczoraj.
    /// Zmienia: nic (czyste funkcje). Używane przez: ActivityStatusSystem, widoki (ostrzeżenia).
    /// </summary>
    public static class ActivityRules
    {
        public static int RestPoints(GameState state, int residentId)
        {
            return state.Assignments.GetPoints(residentId, AssignmentPlan.RestId);
        }

        // Szansa (0..1) na status ryzyka stanowiska przy dzisiejszych punktach mieszkańca.
        public static float RiskChance(GameState state, Resident resident, PositionDefinition position)
        {
            if (position.RiskStatusId == null)
                return 0f;
            int points = state.Assignments.GetPoints(resident.Id, position.Id);
            float chance = points * state.Config.RiskChancePerPoint;
            chance *= (100 + StatusRules.NegativeChancePercent(resident)) / 100f;
            return Math.Max(0f, Math.Min(1f, chance));
        }

        public static bool IsFullWorkDay(GameState state, Resident resident)
        {
            int available = AssignmentRules.AvailablePoints(state, resident);
            return available > 0
                && RestPoints(state, resident.Id) == 0
                && state.Assignments.PointsUsedBy(resident.Id) >= available;
        }

        public static bool QualifiesForRested(GameState state, Resident resident, EveningReport report)
        {
            return RestPoints(state, resident.Id) > 0
                && !Contains(report.HungryResidentIds, resident.Id)
                && !Contains(report.ThirstyResidentIds, resident.Id);
        }

        // Stanowisko, na którym mieszkaniec zdobywa Wprawę, albo null.
        public static string SkillPositionId(GameState state, Resident resident)
        {
            int min = state.Config.SkillMinPoints;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (state.Assignments.GetPoints(resident.Id, position.Id) >= min
                    && state.PreviousAssignments.GetPoints(resident.Id, position.Id) >= min)
                    return position.Id;
            }
            return null;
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
