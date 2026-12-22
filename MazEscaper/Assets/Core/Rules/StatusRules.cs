using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły statusów z GDD 5.8 (zabezpieczenie przed spiralą kar).
    /// - najwyżej MaxNegativeStatuses negatywnych naraz, ten sam negatywny się nie nakłada;
    /// - łączna kara kości najwyżej MaxTotalDicePenalty, osoba zdolna do pracy rzuca co najmniej MinDiceForAbleResident;
    /// - okres ochronny: po końcu statusu negatywnego brak nowych negatywnych z czynności.
    /// Zmienia: nic (czyste funkcje). Używane przez: StatusSystem, AssignmentRules, widoki.
    /// </summary>
    public static class StatusRules
    {
        public static bool Has(Resident resident, string statusId)
        {
            return Find(resident, statusId) != null;
        }

        public static ResidentStatus Find(Resident resident, string statusId)
        {
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.Id == statusId)
                    return status;
            }
            return null;
        }

        public static int NegativeCount(Resident resident)
        {
            int count = 0;
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.IsNegative)
                    count++;
            }
            return count;
        }

        // Łączna kara kości ze statusów, przycięta do limitu z configu.
        public static int DicePenalty(GameConfig config, Resident resident)
        {
            int total = 0;
            foreach (ResidentStatus status in resident.Statuses)
                total += status.Definition.DicePenalty;
            return Math.Min(total, config.MaxTotalDicePenalty);
        }

        // Kości do rzutu rano: bazowe minus kara, ale nie mniej niż minimum dla osoby zdolnej do pracy.
        public static int DiceToRoll(GameConfig config, Resident resident)
        {
            int dice = config.DicePerResident - DicePenalty(config, resident);
            return Math.Max(config.MinDiceForAbleResident, dice);
        }

        // O tyle oczek mniej na każdej kości (Choroba).
        public static int PipPenalty(Resident resident)
        {
            int total = 0;
            foreach (ResidentStatus status in resident.Statuses)
                total += status.Definition.PipPenalty;
            return total;
        }

        // Przerzuty na dzień (Wypoczęty).
        public static int Rerolls(Resident resident)
        {
            int total = 0;
            foreach (ResidentStatus status in resident.Statuses)
                total += status.Definition.Rerolls;
            return total;
        }

        public static bool IsBlocked(Resident resident, string targetId)
        {
            return BlockingStatus(resident, targetId) != null;
        }

        // Status, który blokuje to stanowisko (pierwszy znaleziony), albo null.
        // Odpoczynek nigdy nie jest zablokowany; stanowisko blokuje status z listą albo "bez pracy".
        public static StatusDefinition BlockingStatus(Resident resident, string targetId)
        {
            if (targetId == AssignmentPlan.RestId)
                return null;
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.BlocksAllWork)
                    return status.Definition;
                foreach (string blocked in status.Definition.BlockedPositionIds)
                {
                    if (blocked == targetId)
                        return status.Definition;
                }
            }
            return null;
        }

        // Statusy, które zabierają kości (do pokazania, skąd kara).
        public static List<StatusDefinition> DicePenaltySources(Resident resident)
        {
            var sources = new List<StatusDefinition>();
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.DicePenalty > 0)
                    sources.Add(status.Definition);
            }
            return sources;
        }

        // Dodatkowe oczka ze statusów dotyczących tego stanowiska (Wprawa).
        public static int PipBonus(Resident resident, string positionId)
        {
            int total = 0;
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.TargetId == positionId)
                    total += status.Definition.PipBonus;
            }
            return total;
        }

        // Zmiana szansy na statusy negatywne z czynności (Wypoczęty -50%), nie mniej niż -100%.
        public static int NegativeChancePercent(Resident resident)
        {
            int total = 0;
            foreach (ResidentStatus status in resident.Statuses)
                total += status.Definition.NegativeChancePercent;
            return Math.Max(-100, total);
        }

        public static bool IsProtected(GameState state, Resident resident)
        {
            return state.CurrentDay <= resident.ProtectedUntilDay;
        }

        // Mieszkaniec w konflikcie (status z BlocksWorkWithTarget), który ma dziś punkty na tym celu, albo null.
        // Odpoczynek wspólny wolno (GDD 4.9: nie mogą pracować razem na jednym stanowisku).
        public static Resident ConflictPartnerOn(GameState state, Resident resident, string targetId)
        {
            if (targetId == AssignmentPlan.RestId)
                return null;
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (!status.Definition.BlocksWorkWithTarget || !int.TryParse(status.TargetId, out int partnerId))
                    continue;
                Resident partner = AssignmentRules.FindResident(state, partnerId);
                if (partner != null && state.Assignments.DiceCount(partnerId, targetId) > 0)
                    return partner;
            }
            return null;
        }

        // Suma kar do szansy opcji z rzutem od statusów członków ekipy, w punktach procentowych (Zmęczenie).
        public static int ExpeditionChancePenaltyPercent(GameState state, IEnumerable<int> memberIds)
        {
            int total = 0;
            foreach (int id in memberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member == null)
                    continue;
                foreach (ResidentStatus status in member.Statuses)
                    total += status.Definition.ExpeditionChancePenaltyPercent;
            }
            return total;
        }

        // Czy status może zostać nadany. fromActivity: status z czynności (podlega okresowi ochronnemu).
        // Pozytywny status, który już jest, można nadać ponownie (odświeża czas trwania).
        public static bool CanReceive(GameState state, Resident resident, StatusDefinition definition, bool fromActivity)
        {
            if (!definition.IsNegative)
                return true;
            if (Has(resident, definition.Id))
                return false;
            if (NegativeCount(resident) >= state.Config.MaxNegativeStatuses)
                return false;
            if (fromActivity && IsProtected(state, resident))
                return false;
            return true;
        }
    }
}
