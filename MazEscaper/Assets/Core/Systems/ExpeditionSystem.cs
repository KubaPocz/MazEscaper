using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: przebieg wysłanej wyprawy (GDD 2.2, 3.4-3.7).
    /// Każdego ranka poza osadą: zdarzenia dnia (ExpeditionEventSystem);
    /// po decyzjach gracza w dniu powrotu "Zapada noc" sprawdza, czy ekipa zdąży przed nocą. Każdy wieczór poza osadą: ekipa je własne zapasy (brak = Głód/Pragnienie i stres).
    /// Każdy dzień w labiryncie daje stres, a noc także Zmęczenie i więcej stresu (najwięcej w groźnym sektorze).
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
                        expedition.Mission == MissionType.Escape
                            ? $"Cała osada wyruszyła do Wyjścia w {state.Labyrinth.LabelOf(expedition.Target)}: {MemberNames(state, expedition)}."
                            : $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} wyruszyła: {MemberNames(state, expedition)}.");
                    ExpeditionEventSystem.RollRandomEvents(state, expedition);
                }
                else
                {
                    ExpeditionEventSystem.RollExtraDayEvents(state, expedition);
                }
                ExpeditionEventSystem.CheckArrival(state, expedition);
            }
        }

        public static void Evening(GameState state)
        {
            foreach (Expedition expedition in new List<Expedition>(state.Expeditions))
            {
                if (expedition.IsFinished || !expedition.IsAwayOn(state.CurrentDay))
                    continue;

                bool night = state.CurrentDay != expedition.ReturnDay;
                // Hamak: noc bez stresu i Zmęczenia.
                EquipmentItem hammock = night ? EquipmentRules.NightRest(expedition.Items) : null;
                EatSupplies(state, expedition, night && hammock == null);

                if (night)
                    SpendNight(state, expedition, hammock);
                else
                    Resolve(state, expedition);
            }
        }

        // Każdy członek ekipy dostaje całą dawkę z zapasów wyprawy albo nic (jak racje w osadzie, GDD 4.5).
        // Stres całego dnia (labirynt, brak, noc) rozliczany razem.
        private static void EatSupplies(GameState state, Expedition expedition, bool hardNight)
        {
            GameConfig config = state.Config;
            StatusDefinition hunger = state.Content.FindStatus(StatusIds.Hunger);
            StatusDefinition thirst = state.Content.FindStatus(StatusIds.Thirst);
            int labyrinthDay = StressRules.LabyrinthDay(config, ExpeditionEventRules.CrewSize(state, expedition),
                EquipmentRules.StressReliefPerDay(expedition.Items));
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

                var stress = new List<StressFactor> { new StressFactor(StressReason.LabyrinthDay, labyrinthDay) };
                if (shortage)
                    stress.Add(new StressFactor(StressReason.Shortage, config.StressFromShortage));
                if (hardNight)
                    stress.Add(StressRules.LabyrinthNight(state, expedition.Target));
                StressSystem.Apply(state, member, stress);
            }
        }

        private static void SpendNight(GameState state, Expedition expedition, EquipmentItem hammock)
        {
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)}: ekipa nocuje w labiryncie"
                + (hammock != null ? $" ({hammock.Name}: bez Zmęczenia i dodatkowego stresu)." : "."));
            if (hammock != null)
            {
                hammock.Use();
                return;
            }
            StatusDefinition fatigue = state.Content.FindStatus(StatusIds.Fatigue);
            foreach (Resident member in Members(state, expedition))
            {
                if (fatigue != null)
                    StatusSystem.Grant(state, member, fatigue, true);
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
            var parts = new List<string>();
            List<Resident> survivors = Members(state, expedition);

            if (survivors.Count == 0)
            {
                // Nikt nie wrócił: zapasy i łup zostają w labiryncie.
                expedition.Result = new ExpeditionResult(false, target.LootResource, 0, 0,
                    expedition.ReturnDay - expedition.DepartureDay, 0, 0, 0, expedition.TurnedBack, true);
                state.EventLog.Add(state.CurrentDay, state.Phase, $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} nie wróciła.");
                return;
            }

            bool foundElement = false;
            bool escaped = false;
            int depositGain = 0;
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
                {
                    target.State = SectorState.Mapped;
                    depositGain = DepositSystem.SectorMapped(state, target);
                    foreach (Resident member in survivors)
                        ChronicleSystem.Add(state, ChronicleKind.Mapped, member, target.Id.ToString());
                    if (target.Location == SectorLocation.Exit)
                        ChronicleSystem.Add(state, ChronicleKind.ExitFound);
                }
                mapped = true;
                // Kto zmapował sektor z częściami, zabiera od razu jedną.
                parts.AddRange(target.TakeParts(1));
                if (EquipmentRules.ScoutsNeighbours(expedition.Items))
                    ScoutNeighbours(state, target);
            }
            else if (target.LootResource == ResourceType.Parts)
            {
                parts.AddRange(target.TakeParts(target.PartIds.Count));
                target.State = SectorState.Explored;
                // Skrzynia w sektorze z częściami: procent od kilku sztuk to nic, więc jest w niej jedna część.
                string extra = expedition.BonusLootPercent > 0 ? PartSystem.RandomPart(state) : null;
                if (extra != null)
                    parts.Add(extra);
                bonus = extra != null ? 1 : 0;
                found = stored = parts.Count;
            }
            else
            {
                foreach (Resident unused in survivors)
                    found += state.Random.NextInt(config.GatherPerMemberMin, config.GatherPerMemberMax + 1);
                found = Math.Min(ExpeditionRules.WithLootBonus(expedition.Items, found), target.LootRemaining);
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

            // Punkt orientacyjny widać dopiero na mapie, więc wskazówkę daje samo zmapowanie.
            if (mapped && target.Landmark != Landmark.None)
            {
                Clue clue = DiarySystem.Find(state, target);
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"{ClueWords.Name(target.Landmark)} w strefie {target.Label}. {ClueWords.Sentence(state.Labyrinth, clue)}");
            }

            StoreFinds(state, expedition);
            parts.AddRange(expedition.PartFinds);
            StoreParts(state, expedition, parts);
            StoreSchematics(state, expedition);
            List<int> wornOut = ReturnEquipment(state, expedition);
            HazardSystem.Roll(state, target, state.Random);
            int foodReturned = state.Storehouse.Food.AddResource(expedition.FoodLeft);
            int waterReturned = state.Storehouse.Water.AddResource(expedition.WaterLeft);
            foreach (Resident member in survivors)
                member.Experience += config.ExpeditionExperience;

            int nights = expedition.ReturnDay - expedition.DepartureDay;
            foreach (Resident member in nights > 0 ? survivors : new List<Resident>())
                ChronicleSystem.Add(state, StatusRules.IsWounded(member) ? ChronicleKind.HardNight : ChronicleKind.SafeNight, member);
            WishSystem.CrewReturned(state, expedition, survivors);
            expedition.Result = new ExpeditionResult(mapped, target.LootResource, found, stored,
                nights, foodReturned, waterReturned, bonus, expedition.TurnedBack, false, foundElement, escaped,
                parts, wornOut, expedition.SchematicFinds, depositGain);
            state.EventLog.Add(state.CurrentDay, state.Phase, ResultText(state, expedition));
            if (foundElement)
                LogEscapeElement(state);
        }

        // Przedmioty działające całą drogę (Latarka) tracą użycie; co ma jeszcze użycia, wraca do osady, a ze zużytych
        // zostaje najwyżej część odzyskana dzięki Drutowi. Zwraca numery zużytych.
        private static List<int> ReturnEquipment(GameState state, Expedition expedition)
        {
            var wornOut = new List<int>();
            foreach (EquipmentItem item in expedition.Items)
            {
                if (item.Definition.WorksWholeExpedition)
                    item.Use();
                if (!item.IsWornOut)
                {
                    state.Equipment.Add(item);
                    continue;
                }
                wornOut.Add(item.Id);
                if (item.ReturnPart != null)
                    state.Parts.Add(item.ReturnPart.Id);
                state.EventLog.Add(state.CurrentDay, state.Phase, item.ReturnPart != null
                    ? $"{item.Name}: zużyty przedmiot, odzyskana część: {item.ReturnPart.Name}."
                    : $"{item.Name}: zużyty przedmiot.");
            }
            return wornOut;
        }

        private static void StoreParts(GameState state, Expedition expedition, List<string> parts)
        {
            if (parts.Count == 0)
                return;
            var names = new List<string>();
            foreach (string id in parts)
            {
                state.Parts.Add(id);
                names.Add(state.Content.FindPart(id).Name);
            }
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} przyniosła części: {string.Join(", ", names)}.");
        }

        private static void StoreSchematics(GameState state, Expedition expedition)
        {
            foreach (Schematic schematic in expedition.SchematicFinds)
            {
                state.Schematics.Add(schematic);
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} przyniosła schemat: {SchematicRules.Name(state.Content, schematic)}.");
            }
        }

        // Luneta: z nowego sektora widać łup w sąsiednich, do których prowadzi przejście.
        private static void ScoutNeighbours(GameState state, Sector sector)
        {
            foreach (Sector neighbour in state.Labyrinth.Neighbors(sector))
            {
                if (!neighbour.IsKnown)
                    neighbour.IsScouted = true;
            }
        }

        // Znaleziska ze zdarzeń trafiają do magazynu także po przerwanej misji (ekipa je niesie).
        private static void StoreFinds(GameState state, Expedition expedition)
        {
            foreach (KeyValuePair<ResourceType, int> find in expedition.Finds)
            {
                int stored = state.Storehouse.Get(find.Key).AddResource(find.Value);
                string lost = stored < find.Value ? $" (magazyn pełny: przepadło {find.Value - stored})" : "";
                state.EventLog.Add(state.CurrentDay, state.Phase,
                    $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} przyniosła znalezisko: {find.Value} {ResourceWords.Genitive(find.Key)}{lost}.");
            }
        }

        // Element wyjęty w Komorze mechanizmu trafia do osady (GDD 8.1).
        private static bool TakeEscapeElement(GameState state, Sector target)
        {
            if (!target.HasEscapeElement)
                return false;
            target.HasEscapeElement = false;
            state.EscapeElementsFound++;
            ChronicleSystem.Add(state, ChronicleKind.ElementFound);
            return true;
        }

        private static void LogEscapeElement(GameState state)
        {
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Element ucieczki zdobyty ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}).");
            if (!EscapeRules.IsExitOpen(state))
                return;
            Sector exit = EscapeRules.LocatedExit(state);
            state.EventLog.Add(state.CurrentDay, state.Phase, exit != null
                ? $"Otworzyło się Wyjście w strefie {exit.Label}. Cała osada może ruszać."
                : "Otworzyło się Wyjście. Trzeba je znaleźć: wskazówki dają punkty orientacyjne i ślady.");
        }

        private static string ResultText(GameState state, Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            string head = $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)} wróciła";
            if (result.TurnedBack)
                return head + ": misja przerwana.";
            if (result.Escaped)
                return $"Osada dotarła do Wyjścia w {state.Labyrinth.LabelOf(expedition.Target)}. Ucieczka!";
            if (result.Mapped)
                return head + ": strefa zmapowana.";
            if (result.LootResource == ResourceType.Parts)
                return head + ": strefa przeszukana.";
            if (result.LootFound == 0)
                return head + ".";
            string text = $"{head}: przyniesiono {result.LootFound} {ResourceWords.Genitive(result.LootResource)}";
            if (result.LootStored < result.LootFound)
                text += $" (magazyn pełny: przepadło {result.LootFound - result.LootStored})";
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
