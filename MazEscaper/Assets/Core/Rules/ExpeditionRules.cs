using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły wypraw (GDD 2.2, 3.1-3.5): kto jest poza osadą, ocena planu (czas, dni, zapasy,
    /// ryzyko, łup) i powód blokady. Planuje się wieczorem, ekipa wyrusza następnego ranka.
    /// Czas misji: dojście i powrót po znanej drodze (TravelTimePerSector za przejście) plus czynność
    /// (mapowanie albo przeszukanie). Ponad budżet dnia = nocleg (2 dni), ponad budżet dwóch dni = za daleko.
    /// Zmienia: nic (czyste funkcje). Używane przez: komendy, ExpeditionSystem, zużycie, prognozę, widoki.
    /// </summary>
    public static class ExpeditionRules
    {
        public static int ActiveCount(GameState state)
        {
            int count = 0;
            foreach (Expedition expedition in state.Expeditions)
            {
                if (!expedition.IsFinished)
                    count++;
            }
            return count;
        }

        public static Expedition FindActive(GameState state)
        {
            foreach (Expedition expedition in state.Expeditions)
            {
                if (!expedition.IsFinished)
                    return expedition;
            }
            return null;
        }

        // Wyprawa, na której mieszkaniec jest w danym dniu, albo null.
        public static Expedition ExpeditionOf(GameState state, int residentId, int day)
        {
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsAwayOn(day) && expedition.Includes(residentId))
                    return expedition;
            }
            return null;
        }

        public static bool IsAway(GameState state, int residentId, int day)
        {
            return ExpeditionOf(state, residentId, day) != null;
        }

        public static bool IsAwayToday(GameState state, int residentId)
        {
            return IsAway(state, residentId, state.CurrentDay);
        }

        // Mieszkańcy obecni w osadzie w danym dniu (dayOffset od dziś): tylko oni jedzą z magazynu i pracują.
        public static List<Resident> AtHome(GameState state, int dayOffset = 0)
        {
            var residents = new List<Resident>();
            foreach (Resident resident in state.Residents)
            {
                if (!IsAway(state, resident.Id, state.CurrentDay + dayOffset))
                    residents.Add(resident);
            }
            return residents;
        }

        // Wyprawy, które wróciły dzisiejszego wieczoru (raport wieczorny).
        public static List<Expedition> ReturnedToday(GameState state)
        {
            var returned = new List<Expedition>();
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsFinished && expedition.ReturnDay == state.CurrentDay)
                    returned.Add(expedition);
            }
            return returned;
        }

        // Domyślna misja dla wybranego sektora: nieznany mapujemy, znany przeszukujemy.
        public static MissionType DefaultMission(GameState state, Sector sector)
        {
            if (sector.Location == SectorLocation.Exit && EscapeRules.IsExitOpen(state))
                return MissionType.Escape;
            return sector.IsKnown ? MissionType.Gathering : MissionType.Mapping;
        }

        // Ucieczka: dotarcie do Wyjścia, bez czynności na miejscu.
        public static int ActionTime(GameConfig config, MissionType mission)
        {
            switch (mission)
            {
                case MissionType.Mapping: return config.MappingTimeCost;
                case MissionType.Escape: return 0;
                default: return config.SearchLocationTimeCost;
            }
        }

        // Najdalszy sektor (w przejściach od bazy), do którego wyprawa zdąży z noclegiem: tam i z powrotem plus czynność.
        public static int MaxReachDistance(GameConfig config, MissionType mission)
        {
            int budget = config.MissionTimeBudget * config.ExpeditionDurationWithNightDays - ActionTime(config, mission);
            return Math.Max(1, budget / (2 * Math.Max(1, config.TravelTimePerSector)));
        }

        // Szansa wypadku (zgubienie drogi, GDD 6.2) wg zagrożenia celu; najlepsza cecha w ekipie ją zmienia
        // (Tropiciel: o połowę mniej, GDD 5.7).
        public static float AccidentChance(GameState state, ThreatLevel threat, IEnumerable<int> memberIds)
        {
            GameConfig config = state.Config;
            float chance;
            switch (threat)
            {
                case ThreatLevel.Low: chance = config.AccidentChanceLowThreat; break;
                case ThreatLevel.Medium: chance = config.AccidentChanceMediumThreat; break;
                default: chance = config.AccidentChanceHighThreat; break;
            }

            int bestPercent = 0;
            foreach (int id in memberIds)
            {
                Resident resident = AssignmentRules.FindResident(state, id);
                if (resident != null && resident.Trait != null)
                    bestPercent = Math.Min(bestPercent, resident.Trait.ExpeditionAccidentPercent);
            }
            return Math.Max(0f, Math.Min(1f, chance * (100 + bestPercent) / 100f));
        }

        // Status, przez który mieszkaniec nie może iść na wyprawę (np. Wyczerpanie), albo null.
        public static StatusDefinition BlockingStatus(Resident resident)
        {
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.BlocksAllWork || status.Definition.BlocksExpedition)
                    return status.Definition;
            }
            return null;
        }

        // Czy mieszkaniec może dołączyć do wyprawy w dniach firstDay..lastDay.
        public static bool CanJoin(GameState state, int residentId, int firstDay, int lastDay)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident == null || BlockingStatus(resident) != null)
                return false;
            for (int day = firstDay; day <= lastDay; day++)
            {
                if (IsAway(state, residentId, day))
                    return false;
            }
            return true;
        }

        public static ExpeditionEstimate Estimate(GameState state, ExpeditionPlan plan)
        {
            GameConfig config = state.Config;
            Labyrinth labyrinth = state.Labyrinth;
            Sector target = labyrinth.Get(plan.Target);
            int departureDay = state.CurrentDay + 1;
            int members = plan.MemberIds.Count;

            int? path = target != null ? LabyrinthRules.KnownPathLength(labyrinth, plan.Target) : null;
            int travel = (path ?? 0) * config.TravelTimePerSector;
            int action = ActionTime(config, plan.Mission);
            int total = travel * 2 + action;
            int budget = config.MissionTimeBudget;
            int days = total <= budget ? 1 : config.ExpeditionDurationWithNightDays;
            int supplyDays = days + (plan.ExtraSupplyDay ? 1 : 0);
            int food = members * config.ExpeditionFoodPerPersonPerDay * supplyDays;
            int water = members * config.ExpeditionWaterPerPersonPerDay * supplyDays;

            float? accident = target != null && target.IsKnown && !target.IsBase
                ? AccidentChance(state, target.Threat, plan.MemberIds)
                : (float?)null;

            int lootMin = 0;
            int lootMax = 0;
            if (target != null && target.IsKnown && plan.Mission == MissionType.Gathering)
            {
                lootMin = Math.Min(target.LootRemaining, members * config.GatherPerMemberMin);
                lootMax = Math.Min(target.LootRemaining, members * config.GatherPerMemberMax);
            }

            ExpeditionBlockReason reason = BlockReason(state, plan, target, path, total, days, food, water, departureDay);
            return new ExpeditionEstimate(reason, travel, action, budget, days, supplyDays, food, water, accident,
                lootMin, lootMax, departureDay);
        }

        private static ExpeditionBlockReason BlockReason(GameState state, ExpeditionPlan plan, Sector target, int? path,
            int total, int days, int food, int water, int departureDay)
        {
            GameConfig config = state.Config;
            if (state.IsOver)
                return ExpeditionBlockReason.GameOver;
            if (state.Phase != Phase.Evening)
                return ExpeditionBlockReason.NotEveningPhase;
            if (ActiveCount(state) >= config.MaxActiveExpeditions)
                return ExpeditionBlockReason.TooManyExpeditions;
            if (state.Morale <= config.MoraleRefusesExpeditions)
                return ExpeditionBlockReason.LowMorale;
            if (target == null)
                return ExpeditionBlockReason.UnknownTarget;
            if (target.IsBase)
                return ExpeditionBlockReason.TargetIsBase;
            if (!path.HasValue)
                return ExpeditionBlockReason.TargetUnreachable;
            if (plan.Mission == MissionType.Escape && target.Location != SectorLocation.Exit)
                return ExpeditionBlockReason.NotAnExit;
            if (plan.Mission == MissionType.Escape && !EscapeRules.IsExitOpen(state))
                return ExpeditionBlockReason.ExitClosed;
            if (plan.Mission == MissionType.Mapping && target.IsKnown)
                return ExpeditionBlockReason.AlreadyMapped;
            if (plan.Mission == MissionType.Gathering && !target.IsKnown)
                return ExpeditionBlockReason.NotMappedYet;
            if (plan.Mission == MissionType.Gathering && target.LootRemaining <= 0)
                return ExpeditionBlockReason.NoLootLeft;
            if (plan.MemberIds.Count < config.MinCrewSize)
                return ExpeditionBlockReason.TooFewMembers;
            if (plan.MemberIds.Count > config.MaxCrewSize)
                return ExpeditionBlockReason.TooManyMembers;

            var seen = new HashSet<int>();
            int returnDay = departureDay + days - 1;
            foreach (int id in plan.MemberIds)
            {
                if (!seen.Add(id) || !CanJoin(state, id, departureDay, returnDay))
                    return ExpeditionBlockReason.MemberUnavailable;
            }

            if (total > config.MissionTimeBudget * config.ExpeditionDurationWithNightDays)
                return ExpeditionBlockReason.TooFar;
            if (food > state.Storehouse.Food.CurrentAmount || water > state.Storehouse.Water.CurrentAmount)
                return ExpeditionBlockReason.NotEnoughSupplies;
            return ExpeditionBlockReason.None;
        }
    }
}
