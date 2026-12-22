using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: przebieg wysłanej wyprawy (GDD 2.2, 3.4-3.7).
    /// Rano w dniu wymarszu: wpis do dziennika i zdarzenia losowe (ExpeditionEventSystem). Rano w dniu powrotu:
    /// raz losowany wypadek (zgubienie drogi) zabiera czas; po decyzjach gracza "Zapada noc" sprawdza, czy ekipa
    /// zdąży przed nocą. Każdy wieczór poza osadą: ekipa je własne zapasy (brak = Głód/Pragnienie i stres).
    /// Noc w labiryncie daje Zmęczenie, a w sektorze o wysokim zagrożeniu także stres.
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
                if (expedition.IsFinished || !expedition.IsAwayOn(state.CurrentDay))
                    continue;
                if (expedition.DepartureDay == state.CurrentDay)
                {
                    state.EventLog.Add(state.CurrentDay, state.Phase,
                        $"Wyprawa do {expedition.Target.Label} wyruszyla: {MemberNames(state, expedition)}.");
                    ExpeditionEventSystem.RollRandomEvents(state, expedition);
                    ExpeditionEventSystem.CheckChamberArrival(state, expedition);
                }
                if (state.CurrentDay == expedition.ReturnDay && !expedition.AccidentRolled)
                    RollAccident(state, expedition);
                ExpeditionEventSystem.CheckNightfall(state, expedition);
            }
        }

        public static void Evening(GameState state)
        {
            foreach (Expedition expedition in new List<Expedition>(state.Expeditions))
            {
                if (expedition.IsFinished || !expedition.IsAwayOn(state.CurrentDay))
                    continue;

                EatSupplies(state, expedition);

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
                bool shortage = expedition.FoodLeft < config.ExpeditionFoodPerPersonPerDay
                    || expedition.WaterLeft < config.ExpeditionWaterPerPersonPerDay;
                if (expedition.FoodLeft >= config.ExpeditionFoodPerPersonPerDay)
                    expedition.FoodLeft -= config.ExpeditionFoodPerPersonPerDay;
                else if (hunger != null)
                    StatusSystem.Grant(state, member, hunger, false);

                if (expedition.WaterLeft >= config.ExpeditionWaterPerPersonPerDay)
                    expedition.WaterLeft -= config.ExpeditionWaterPerPersonPerDay;
                else if (thirst != null)
                    StatusSystem.Grant(state, member, thirst, false);

                if (shortage)
                    StressSystem.Apply(state, member, StressReason.Shortage, config.StressFromShortage);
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
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {expedition.Target.Label}: ekipa zabladzila (+{state.Config.AccidentTimeCost} czasu).");
        }

        private static void SpendNight(GameState state, Expedition expedition)
        {
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Wyprawa do {expedition.Target.Label}: ekipa nocuje w labiryncie.");
            StatusDefinition fatigue = state.Content.FindStatus(StatusIds.Fatigue);
            bool dangerous = StressRules.IsDangerousNight(state, expedition.Target);
            foreach (Resident member in Members(state, expedition))
            {
                if (fatigue != null)
                    StatusSystem.Grant(state, member, fatigue, true);
                if (dangerous)
                    StressSystem.Apply(state, member, StressReason.DangerousNight, state.Config.StressFromDangerousNight);
            }
        }

        private static void Resolve(GameState state, Expedition expedition)
        {
            GameConfig config = state.Config;
            Sector target = state.Labyrinth.Get(expedition.Target);
            bool mapped = false;
            int found = 0;
            int bonus = 0;
            int stored = 0;
            List<Resident> survivors = Members(state, expedition);

            if (survivors.Count == 0)
            {
                // Nikt nie wrócił: zapasy i łup zostają w labiryncie.
                expedition.Result = new ExpeditionResult(false, target.LootResource, 0, 0, expedition.HadAccident,
                    expedition.ReturnDay - expedition.DepartureDay, 0, 0, 0, expedition.TurnedBack, true);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"Wyprawa do {expedition.Target.Label} nie wrocila.");
                return;
            }

            bool foundElement = false;
            bool escaped = false;
            if (expedition.TurnedBack)
            {
                // Misja przerwana: bez mapy i łupu.
            }
            else if (expedition.Mission == MissionType.Escape)
            {
                // GDD 8.1: dotarcie do otwartego Wyjścia kończy grę wygraną.
                target.State = SectorState.Explored;
                escaped = true;
                state.Outcome = GameOutcome.Escaped;
            }
            else if (expedition.Mission == MissionType.Mapping)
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
                // Dodatek ze zdarzeń (skrzynia) jest ponad zasób sektora.
                bonus = found * expedition.BonusLootPercent / 100;
                found += bonus;
                stored = state.Storehouse.Get(target.LootResource).AddResource(found);
            }
            // Element wyjęty w Komorze (zdarzenie) ekipa niesie także po zawróceniu.
            if (expedition.CarriesElement)
                foundElement = TakeEscapeElement(state, target);

            StoreFinds(state, expedition);
            int foodReturned = state.Storehouse.Food.AddResource(expedition.FoodLeft);
            int waterReturned = state.Storehouse.Water.AddResource(expedition.WaterLeft);
            foreach (Resident member in survivors)
                member.Experience += config.ExpeditionExperience;

            int nights = expedition.ReturnDay - expedition.DepartureDay;
            expedition.Result = new ExpeditionResult(mapped, target.LootResource, found, stored, expedition.HadAccident,
                nights, foodReturned, waterReturned, bonus, expedition.TurnedBack, false, foundElement, escaped);
            state.EventLog.Add(state.CurrentDay, state.Phase, ResultText(expedition));
            if (foundElement)
                LogEscapeElement(state);
        }

        // Znaleziska ze zdarzeń trafiają do magazynu także po przerwanej misji (ekipa je niesie).
        private static void StoreFinds(GameState state, Expedition expedition)
        {
            foreach (KeyValuePair<ResourceType, int> find in expedition.Finds)
            {
                int stored = state.Storehouse.Get(find.Key).AddResource(find.Value);
                string lost = stored < find.Value ? $" (magazyn pelny: przepadlo {find.Value - stored})" : "";
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {expedition.Target.Label} przyniosla znalezisko: {find.Value} {ResourceWords.Genitive(find.Key)}{lost}.");
            }
        }

        // Element wyjęty w Komorze mechanizmu trafia do osady (GDD 8.1).
        private static bool TakeEscapeElement(GameState state, Sector target)
        {
            if (!target.HasEscapeElement)
                return false;
            target.HasEscapeElement = false;
            state.EscapeElementsFound++;
            return true;
        }

        private static void LogEscapeElement(GameState state)
        {
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Element ucieczki zdobyty ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}).");
            if (!EscapeRules.IsExitOpen(state))
                return;
            Sector exit = EscapeRules.Find(state.Labyrinth, SectorLocation.Exit);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Otworzylo sie Wyjscie: sektor {exit.Label}. Wyslij tam wyprawe.");
        }

        private static string ResultText(Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            string head = $"Wyprawa do {expedition.Target.Label} wrocila";
            if (result.TurnedBack)
                return head + ": misja przerwana.";
            if (result.Escaped)
                return $"Wyprawa dotarla do Wyjscia w {expedition.Target.Label}. Ucieczka!";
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
