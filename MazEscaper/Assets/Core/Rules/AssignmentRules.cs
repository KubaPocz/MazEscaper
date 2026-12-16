using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły przydziału punktów akcji (co wolno przydzielić i cofnąć).
    /// Wejście: GameState. Zmienia: nic (czyste funkcje, może je wołać widok).
    /// Używane przez: komendy przydziału, widoki.
    /// </summary>
    public static class AssignmentRules
    {
        public static Resident FindResident(GameState state, int residentId)
        {
            foreach (Resident resident in state.Residents)
            {
                if (resident.Id == residentId)
                    return resident;
            }
            return null;
        }

        // PA mieszkańca na dziś: bazowe minus kary ze statusów (z limitami GDD 5.8); na wyprawie 0 (GDD 2.2).
        public static int AvailablePoints(GameState state, Resident resident)
        {
            if (ExpeditionRules.IsAwayToday(state, resident.Id))
                return 0;
            return StatusRules.AvailablePoints(state.Config, resident);
        }

        //returns free points of resident with this id
        public static int FreePoints(GameState state, int residentId)
        {
            Resident resident = FindResident(state, residentId);
            if (resident == null)
                return 0;
            int free = AvailablePoints(state, resident) - state.Assignments.PointsUsedBy(residentId);
            return Math.Max(0, free);
        }

        // Cele przydziału na dziś w kolejności kolumn: stanowiska, dostępne dziś czynności (np. Ognisko
        // przy Mroźnej nocy), na końcu odpoczynek.
        public static List<string> TargetsToday(GameState state)
        {
            var targets = new List<string>();
            foreach (PositionDefinition position in state.Content.Positions)
                targets.Add(position.Id);
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (ActionRules.IsAvailable(state, action))
                    targets.Add(action.Id);
            }
            targets.Add(AssignmentPlan.RestId);
            return targets;
        }

        public static bool CanAssign(GameState state, int residentId, string targetId)
        {
            return BlockReason(state, residentId, targetId) == AssignBlockReason.None;
        }

        // Dlaczego nie można dodać punktu (None = można). Status sprawdzany przed wolnymi PA,
        // żeby gracz widział trwałą przyczynę (Oparzenie), a nie chwilową (brak punktów).
        public static AssignBlockReason BlockReason(GameState state, int residentId, string targetId)
        {
            if (state.Phase != Phase.Day)
                return AssignBlockReason.NotDayPhase;
            Resident resident = FindResident(state, residentId);
            if (resident == null)
                return AssignBlockReason.UnknownResident;
            if (ExpeditionRules.IsAwayToday(state, residentId))
                return AssignBlockReason.OnExpedition;

            if (targetId == AssignmentPlan.RestId)
            {
                if (FreePoints(state, residentId) <= 0)
                    return AssignBlockReason.NoFreePoints;
                if (state.Assignments.GetPoints(residentId, targetId) >= state.Config.RestPointsPerResident)
                    return AssignBlockReason.RestLimitReached;
                return AssignBlockReason.None;
            }

            PositionDefinition position = state.Content.FindPosition(targetId);
            ActionDefinition action = position == null ? state.Content.FindAction(targetId) : null;
            if (position == null && action == null)
                return AssignBlockReason.UnknownTarget;
            if (action != null && !ActionRules.IsAvailable(state, action))
                return AssignBlockReason.ActionUnavailable;
            if (StatusRules.IsBlocked(resident, targetId))
                return AssignBlockReason.BlockedByStatus;
            if (StatusRules.ConflictPartnerOn(state, resident, targetId) != null)
                return AssignBlockReason.ConflictWithPartner;
            if (FreePoints(state, residentId) <= 0)
                return AssignBlockReason.NoFreePoints;

            int limit = position != null ? position.PointLimitPerDay : ActionRules.PointLimit(state, action);
            if (state.Assignments.PointsOn(targetId) >= limit)
                return AssignBlockReason.PositionFull;
            if (action != null && !ActionRules.CanAffordOneMore(state, action))
                return AssignBlockReason.NotEnoughResources;
            return AssignBlockReason.None;
        }

        public static bool CanRemove(GameState state, int residentId, string targetId)
        {
            return state.Phase == Phase.Day && state.Assignments.GetPoints(residentId, targetId) > 0;
        }
    }
}