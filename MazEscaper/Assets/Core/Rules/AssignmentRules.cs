using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły przydziału kości (co wolno położyć na cel i zdjąć). Prototyp 2.0, Etap 2.
    /// Dwa poziomy: konkretna kość (BlockReason z indeksem) i "jakakolwiek wolna kość" (BlockReasonAny,
    /// dla widoku i podpowiedzi gotowości fazy).
    /// Wejście: GameState. Zmienia: nic (czyste funkcje, może je wołać widok).
    /// Używane przez: komendy przydziału, widoki, boty.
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

        // Kości mieszkańca na dziś; na wyprawie 0 (GDD 2.2).
        public static int AvailableDice(GameState state, Resident resident)
        {
            return DiceRules.Count(state, resident.Id);
        }

        public static int FreeDiceCount(GameState state, int residentId)
        {
            return DiceRules.FreeDice(state, residentId).Count;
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

        public static bool CanAssign(GameState state, int residentId, int dieIndex, string targetId)
        {
            return BlockReason(state, residentId, dieIndex, targetId) == AssignBlockReason.None;
        }

        // Czy jakaś wolna kość mieszkańca pasuje do celu.
        public static bool CanAssignAny(GameState state, int residentId, string targetId)
        {
            return BlockReasonAny(state, residentId, targetId) == AssignBlockReason.None;
        }

        // Dlaczego nie można położyć tej kości (None = można). Status sprawdzany przed kością,
        // żeby gracz widział trwałą przyczynę (Oparzenie), a nie chwilową (kość za niska).
        public static AssignBlockReason BlockReason(GameState state, int residentId, int dieIndex, string targetId)
        {
            AssignBlockReason reason = TargetReason(state, residentId, targetId);
            if (reason != AssignBlockReason.None)
                return reason;
            if (dieIndex < 0 || dieIndex >= DiceRules.Count(state, residentId))
                return AssignBlockReason.NoSuchDie;
            if (state.Assignments.IsAssigned(residentId, dieIndex))
                return AssignBlockReason.DieAlreadyAssigned;
            if (!DiceRules.MeetsRequirement(state, FindResident(state, residentId), dieIndex, targetId))
                return AssignBlockReason.DieTooLow;
            return AssignBlockReason.None;
        }

        // Jak BlockReason, ale dla dowolnej wolnej kości: None, gdy któraś pasuje; bez wolnych kości NoFreeDice;
        // gdy wolne są, ale żadna nie spełnia wymagania, DieTooLow.
        public static AssignBlockReason BlockReasonAny(GameState state, int residentId, string targetId)
        {
            AssignBlockReason reason = TargetReason(state, residentId, targetId);
            if (reason != AssignBlockReason.None)
                return reason;
            Resident resident = FindResident(state, residentId);
            return DiceRules.SuggestedDie(state, resident, targetId) >= 0 ? AssignBlockReason.None : AssignBlockReason.DieTooLow;
        }

        public static bool CanRemove(GameState state, int residentId, int dieIndex)
        {
            return state.Phase == Phase.Day && state.Assignments.IsAssigned(residentId, dieIndex);
        }

        // Przeniesienie położonej kości na inny cel: liczy się tak, jakby kość była już zdjęta
        // (zwalnia miejsce i wolną kość). Plan po sprawdzeniu jest taki sam jak przed.
        public static AssignBlockReason MoveBlockReason(GameState state, int residentId, int dieIndex, string targetId)
        {
            if (!CanRemove(state, residentId, dieIndex))
                return state.Phase != Phase.Day ? AssignBlockReason.NotDayPhase : AssignBlockReason.NoSuchDie;
            string from = state.Assignments.TargetOf(residentId, dieIndex);
            if (from == targetId)
                return AssignBlockReason.DieAlreadyAssigned;
            state.Assignments.Remove(residentId, dieIndex);
            try
            {
                return BlockReason(state, residentId, dieIndex, targetId);
            }
            finally
            {
                state.Assignments.Add(residentId, dieIndex, from);
            }
        }

        // Upuszczenie kości na cel: wolna jest kładziona, położona przenoszona.
        public static AssignBlockReason DropBlockReason(GameState state, int residentId, int dieIndex, string targetId)
        {
            return state.Assignments.IsAssigned(residentId, dieIndex)
                ? MoveBlockReason(state, residentId, dieIndex, targetId)
                : BlockReason(state, residentId, dieIndex, targetId);
        }

        public static bool CanMove(GameState state, int residentId, int dieIndex, string targetId)
        {
            return MoveBlockReason(state, residentId, dieIndex, targetId) == AssignBlockReason.None;
        }

        // Przyczyny niezależne od wartości kości: faza, osoba, cel, statusy, wolne kości i limity celu.
        private static AssignBlockReason TargetReason(GameState state, int residentId, string targetId)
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
                if (ActivityRules.IsDayOff(state, residentId))
                    return AssignBlockReason.DayOff;
                if (ActivityRules.IsCraftDay(state, residentId))
                    return AssignBlockReason.CraftDay;
                // Dzień wolny to cały dzień: kto ma już kość na pracy, nie odpoczywa.
                if (state.Assignments.DiceUsedBy(residentId) > 0)
                    return AssignBlockReason.HasWork;
                return FreeDiceCount(state, residentId) <= 0 ? AssignBlockReason.NoFreeDice : AssignBlockReason.None;
            }

            PositionDefinition position = state.Content.FindPosition(targetId);
            ActionDefinition action = position == null ? state.Content.FindAction(targetId) : null;
            if (position == null && action == null)
                return AssignBlockReason.UnknownTarget;
            if (action != null && !ActionRules.IsAvailable(state, action))
                return AssignBlockReason.ActionUnavailable;
            if (StatusRules.IsBlocked(resident, targetId))
                return AssignBlockReason.BlockedByStatus;
            if (ActivityRules.IsDayOff(state, residentId))
                return AssignBlockReason.DayOff;
            if (ActivityRules.IsCraftDay(state, residentId))
                return AssignBlockReason.CraftDay;
            if (action != null && action.Kind == ActionKind.Workshop)
            {
                AssignBlockReason workshop = WorkshopReason(state, resident);
                if (workshop != AssignBlockReason.None)
                    return workshop;
            }
            if (StatusRules.ConflictPartnerOn(state, resident, targetId) != null)
                return AssignBlockReason.ConflictWithPartner;
            if (action != null && action.Kind == ActionKind.Talk && TalkRules.Partner(state, residentId) == null)
                return AssignBlockReason.NobodyToTalkTo;
            if (FreeDiceCount(state, residentId) <= 0)
                return AssignBlockReason.NoFreeDice;
            int limit = position != null ? position.DiceLimitPerDay : ActionRules.DiceLimit(state, action);
            if (state.Assignments.DiceOn(targetId) >= limit)
                return AssignBlockReason.PositionFull;
            if (action != null && !ActionRules.CanAffordOneMore(state, action))
                return AssignBlockReason.NotEnoughResources;
            return AssignBlockReason.None;
        }

        // Warsztat: najpierw wybór w oknie Warsztatu, potem jedna osoba na cały dzień (bez innej pracy), a dodatkowe
        // ulepszenie (ponad miejsca ze schematu) zmieści tylko Majsterkowicz.
        private static AssignBlockReason WorkshopReason(GameState state, Resident resident)
        {
            if (state.WorkshopOrder == null)
                return AssignBlockReason.NoWorkshopOrder;
            if (state.Assignments.DiceUsedBy(resident.Id) > 0)
                return AssignBlockReason.HasWork;
            return state.WorkshopOrder.UpgradePartIds.Count > WorkshopRules.UpgradeSlots(state, resident, WorkshopRules.Item(state, state.WorkshopOrder))
                ? AssignBlockReason.NeedsCraftsman
                : AssignBlockReason.None;
        }
    }
}
