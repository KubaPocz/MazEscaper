using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: przebieg wysłanej wyprawy (GDD 2.2, 3.4-3.7).
    /// Rano: wymarsz (wpis do dziennika). Każdy wieczór poza osadą: ekipa je własne zapasy (brak = Głód/Pragnienie).
    /// Wieczór dnia powrotu: raz losowany wypadek (zgubienie drogi) zabiera czas; jeśli przekroczy budżet
    /// zaplanowanych dni, ekipa nocuje i wraca dzień później. Noc w labiryncie daje Zmęczenie.
    /// Powrót: mapowanie odkrywa sektor, zbieranie przynosi surowiec, niezjedzone zapasy wracają do magazynu,
    /// każdy członek ekipy dostaje XP (GDD 5.2).
    /// Zmienia: Expedition, sektory labiryntu, Storehouse, statusy i XP członków, EventLog.
    /// Używane przez: PhaseSystem (rano), EveningPhaseSystem (wieczór).
    /// </summary>
    public static class ExpeditionSystem
    {
        public static void Morning(GameState state)
        {
            foreach (Expedition expedition in state.Expeditions)
            {
                if (expedition.IsFinished || expedition.DepartureDay != state.CurrentDay)
                    continue;
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {expedition.Target.Label} wyruszyla: {MemberNames(state, expedition)}.");
            }
        }

        public static void Evening(GameState state)
        {
            foreach (Expedition expedition in new List<Expedition>(state.Expeditions))
            {
                if (expedition.IsFinished || !expedition.IsAwayOn(state.CurrentDay))
                    continue;

                EatSupplies(state, expedition);
                if (state.CurrentDay == expedition.ReturnDay && !expedition.AccidentRolled)
                    RollAccident(state, expedition);

                if (state.CurrentDay == expedition.ReturnDay)
                    Resolve(state, expedition);
                else
                    SpendNight(state, expedition);
            }
        }

        // Każdy członek ekipy dostaje całą dawkę z zapasów wyprawy albo nic (jak racje w osadzie, GDD 4.5).
        private static void EatSupplies(GameState state, Expedition expedition)
        {
            GameConfig config = state.Config;
            StatusDefinition hunger = state.Content.FindStatus(StatusIds.Hunger);
            StatusDefinition thirst = state.Content.FindStatus(StatusIds.Thirst);
            foreach (Resident member in Members(state, expedition))
            {
                if (expedition.FoodLeft >= config.ExpeditionFoodPerPersonPerDay)
                    expedition.FoodLeft -= config.ExpeditionFoodPerPersonPerDay;
                else if (hunger != null)
                    StatusSystem.Grant(state, member, hunger, false);

                if (expedition.WaterLeft >= config.ExpeditionWaterPerPersonPerDay)
                    expedition.WaterLeft -= config.ExpeditionWaterPerPersonPerDay;
                else if (thirst != null)
                    StatusSystem.Grant(state, member, thirst, false);
            }
        }

        private static void RollAccident(GameState state, Expedition expedition)
        {
            expedition.AccidentRolled = true;
            Sector target = state.Labyrinth.Get(expedition.Target);
            float chance = ExpeditionRules.AccidentChance(state, target.Threat, expedition.MemberIds);
            if (!state.Random.Chance(chance))
                return;

            expedition.HadAccident = true;
            expedition.TimeSpent += state.Config.AccidentTimeCost;
            int plannedDays = expedition.ReturnDay - expedition.DepartureDay + 1;
            if (expedition.TimeSpent > plannedDays * state.Config.MissionTimeBudget)
            {
                expedition.ReturnDay++;
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {expedition.Target.Label}: ekipa zabladzila i nie wroci na noc.");
            }
            else
            {
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {expedition.Target.Label}: ekipa zabladzila, ale zdazyla przed noca.");
            }
        }

        private static void SpendNight(GameState state, Expedition expedition)
        {
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Wyprawa do {expedition.Target.Label}: ekipa nocuje w labiryncie.");
            StatusDefinition fatigue = state.Content.FindStatus(StatusIds.Fatigue);
            if (fatigue == null)
                return;
            foreach (Resident member in Members(state, expedition))
                StatusSystem.Grant(state, member, fatigue, true);
        }

        private static void Resolve(GameState state, Expedition expedition)
        {
            GameConfig config = state.Config;
            Sector target = state.Labyrinth.Get(expedition.Target);
            bool mapped = false;
            int found = 0;
            int stored = 0;

            if (expedition.Mission == MissionType.Mapping)
            {
                if (target.State == SectorState.Unknown)
                    target.State = SectorState.Mapped;
                mapped = true;
            }
            else
            {
                foreach (int unused in expedition.MemberIds)
                    found += state.Random.NextInt(config.GatherPerMemberMin, config.GatherPerMemberMax + 1);
                found = Math.Min(found, target.LootRemaining);
                target.LootRemaining -= found;
                target.State = SectorState.Explored;
                stored = state.Storehouse.Get(target.LootResource).AddResource(found);
            }

            int foodReturned = state.Storehouse.Food.AddResource(expedition.FoodLeft);
            int waterReturned = state.Storehouse.Water.AddResource(expedition.WaterLeft);
            foreach (Resident member in Members(state, expedition))
                member.Experience += config.ExpeditionExperience;

            int nights = expedition.ReturnDay - expedition.DepartureDay;
            expedition.Result = new ExpeditionResult(mapped, target.LootResource, found, stored, expedition.HadAccident,
                nights, foodReturned, waterReturned);
            state.EventLog.Add(state.CurrentDay, state.Phase, ResultText(expedition));
        }

        private static string ResultText(Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            string head = $"Wyprawa do {expedition.Target.Label} wrocila";
            if (result.Mapped)
                return head + ": sektor zmapowany.";
            string text = $"{head}: przyniesiono {result.LootFound} {ResourceWords.Genitive(result.LootResource)}";
            if (result.LootStored < result.LootFound)
                text += $" (magazyn pelny: przepadlo {result.LootFound - result.LootStored})";
            return text + ".";
        }

        private static List<Resident> Members(GameState state, Expedition expedition)
        {
            var members = new List<Resident>();
            foreach (int id in expedition.MemberIds)
            {
                Resident resident = AssignmentRules.FindResident(state, id);
                if (resident != null)
                    members.Add(resident);
            }
            return members;
        }

        private static string MemberNames(GameState state, Expedition expedition)
        {
            var names = new List<string>();
            foreach (Resident member in Members(state, expedition))
                names.Add(member.Name);
            return string.Join(", ", names);
        }
    }
}
