using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły wypraw (GDD 2.2, 3.1-3.5): kto jest poza osadą, ocena planu (czas, dni, zapasy,
    /// kości, łup) i powód blokady. Planuje się wieczorem, ekipa wyrusza następnego ranka.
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

        // Domyślna misja dla wybranego sektora: nieznany mapujemy, znany przeszukujemy, a do otwartego Wyjścia ucieka osada.
        public static MissionType DefaultMission(GameState state, Sector sector)
        {
            if (EscapeRules.CanPlanEscape(state) && sector == EscapeRules.LocatedExit(state))
                return MissionType.Escape;
            return sector.IsKnown ? MissionType.Gathering : MissionType.Mapping;
        }

        // Droga powrotna: tyle co dojście; ucieczka prowadzi tylko w jedną stronę.
        public static int ReturnTime(MissionType mission, int travelTime)
        {
            return mission == MissionType.Escape ? 0 : travelTime;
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

        // Ile czasu misji mieści się w dniach do obecnego dnia powrotu, z premią wyposażenia (Latarka).
        public static int TimeBudget(GameConfig config, Expedition expedition)
        {
            return expedition.TimeBudgetDays * config.MissionTimeBudget + expedition.ExtraTime;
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
            if (resident == null || BlockingStatus(resident) != null || StressRules.IsAfraid(state.Config, resident))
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
            int back = ReturnTime(plan.Mission, travel);
            int total = travel + action + back;
            int budget = config.MissionTimeBudget;
            List<EquipmentItem> items = EquipmentRules.Items(state, plan.ItemIds);
            int extraTime = EquipmentRules.ExtraTime(items);
            int days = total <= budget + extraTime ? 1 : config.ExpeditionDurationWithNightDays;
            int supplyDays = days + (plan.ExtraSupplyDay ? 1 : 0);
            int food = members * config.ExpeditionFoodPerPersonPerDay * supplyDays;
            int water = members * config.ExpeditionWaterPerPersonPerDay * supplyDays;

            int crewDice = 0;
            foreach (int id in plan.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null)
                    crewDice += StatusRules.DiceToRoll(config, member);
            }

            int lootMin = 0;
            int lootMax = 0;
            if (target != null && target.IsKnown && plan.Mission == MissionType.Gathering)
            {
                // Części ekipa zabiera wszystkie, niezależnie od liczby osób i Plecaka.
                bool parts = target.LootResource == ResourceType.Parts;
                lootMin = parts ? target.LootRemaining : Math.Min(target.LootRemaining, WithLootBonus(items, members * config.GatherPerMemberMin));
                lootMax = parts ? target.LootRemaining : Math.Min(target.LootRemaining, WithLootBonus(items, members * config.GatherPerMemberMax));
            }

            int eventsMin = 0;
            int eventsMax = 0;
            if (target != null)
                ExpeditionEventRules.EventCount(state, plan.Mission, target, days, out eventsMin, out eventsMax);

            ExpeditionBlockReason reason = BlockReason(state, plan, target, path, total, days, food, water, departureDay, extraTime);
            return new ExpeditionEstimate(reason, travel, action, budget, days, supplyDays, food, water,
                lootMin, lootMax, departureDay, crewDice, extraTime, back, eventsMin, eventsMax);
        }

        // Łup z przeszukania z premią wyposażenia (Plecak); limit zasobu sektora sprawdza wołający.
        public static int WithLootBonus(IEnumerable<EquipmentItem> items, int loot)
        {
            return loot * (100 + EquipmentRules.LootPercent(items)) / 100;
        }

        private static ExpeditionBlockReason BlockReason(GameState state, ExpeditionPlan plan, Sector target, int? path,
            int total, int days, int food, int water, int departureDay, int extraTime)
        {
            GameConfig config = state.Config;
            if (state.IsOver)
                return ExpeditionBlockReason.GameOver;
            if (state.Phase != Phase.Evening)
                return ExpeditionBlockReason.NotEveningPhase;
            if (ActiveCount(state) >= config.MaxActiveExpeditions)
                return ExpeditionBlockReason.TooManyExpeditions;
            if (target == null)
                return ExpeditionBlockReason.UnknownTarget;
            if (target.IsBase)
                return ExpeditionBlockReason.TargetIsBase;
            if (!path.HasValue)
                return ExpeditionBlockReason.TargetUnreachable;
            if (plan.Mission == MissionType.Escape && target != EscapeRules.LocatedExit(state))
                return ExpeditionBlockReason.NotAnExit;
            if (plan.Mission == MissionType.Escape && !EscapeRules.IsExitOpen(state))
                return ExpeditionBlockReason.ExitClosed;
            if (plan.Mission == MissionType.Mapping && target.IsKnown)
                return ExpeditionBlockReason.AlreadyMapped;
            if (plan.Mission == MissionType.Gathering && !target.IsKnown)
                return ExpeditionBlockReason.NotMappedYet;
            // Po element ucieczki odłożony na później można wrócić także do pustej Komory.
            if (plan.Mission == MissionType.Gathering && target.LootRemaining <= 0 && !target.HasEscapeElement)
                return ExpeditionBlockReason.NoLootLeft;
            // Ucieczka: cała osada niezależnie od limitów ekipy; inne misje: 2-4 osoby.
            bool escape = plan.Mission == MissionType.Escape;
            if (escape && !new HashSet<int>(plan.MemberIds).SetEquals(EscapeRules.Crew(state)))
                return ExpeditionBlockReason.SettlementIncomplete;
            if (!escape && plan.MemberIds.Count < config.MinCrewSize)
                return ExpeditionBlockReason.TooFewMembers;
            if (!escape && plan.MemberIds.Count > config.MaxCrewSize)
                return ExpeditionBlockReason.TooManyMembers;

            var seen = new HashSet<int>();
            int returnDay = departureDay + days - 1;
            foreach (int id in plan.MemberIds)
            {
                if (!seen.Add(id) || !CanJoin(state, id, departureDay, returnDay))
                    return escape ? ExpeditionBlockReason.SettlementNotReady : ExpeditionBlockReason.MemberUnavailable;
            }

            ExpeditionBlockReason equipment = EquipmentRules.BlockReason(state, plan.ItemIds, plan.MemberIds.Count);
            if (equipment != ExpeditionBlockReason.None)
                return equipment;
            if (total > config.MissionTimeBudget * config.ExpeditionDurationWithNightDays + extraTime)
                return ExpeditionBlockReason.TooFar;
            if (food > state.Storehouse.Food.CurrentAmount || water > state.Storehouse.Water.CurrentAmount)
                return ExpeditionBlockReason.NotEnoughSupplies;
            return ExpeditionBlockReason.None;
        }
    }
}
