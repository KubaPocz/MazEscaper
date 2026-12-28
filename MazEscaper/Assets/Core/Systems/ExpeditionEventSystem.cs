using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zdarzenia w trakcie wyprawy (GDD 7.1-7.4).
    /// - Rano: zdarzenia dnia. Wymarsz: niespodzianki pasujące do misji, a po nich zapowiedziane zagrożenia sektora;
    ///   kolejne dni: po jednym. Bez powtórzeń, ważone zagrożeniem celu.
    /// - Choose: wybór gracza; płaci osobą (stres), przedmiotem albo kośćmi, a skutek jest pewny: zmienia czas misji,
    ///   rani członka ekipy, pogarsza ranę, dokłada łup, przerywa misję albo każe nocować.
    /// - Kulminacje na kości: Komora mechanizmu i brama na końcu ucieczki; ekipa rzuca, gdy do nich dociera.
    /// - Systemowe: rana ze zdarzenia losowego wywołuje "Ranny członek ekipy"; gdy po decyzjach czas misji
    ///   przekracza budżet dni do powrotu, "Zapada noc" (bez tej definicji w treści: nocleg automatycznie).
    /// Zmienia: Expedition (Events, TimeSpent, ReturnDay, TurnedBack, BonusLootPercent), statusy członków, EventLog.
    /// Używane przez: ExpeditionSystem.Morning, ResolveExpeditionEventCommand.
    /// </summary>
    public static class ExpeditionEventSystem
    {
        public const string NamePlaceholder = "{name}";
        public const string ItemPlaceholder = "{item}";
        public const string PartPlaceholder = "{part}";

        // Dzień wymarszu: niespodzianki (ExpeditionEventRules.DepartureSurprises), a po nich wszystkie zagrożenia sektora.
        public static void RollRandomEvents(GameState state, Expedition expedition)
        {
            Sector target = state.Labyrinth.Get(expedition.Target);
            ExpeditionEventRules.DepartureSurprises(state.Config, expedition.Mission, out int min, out int max);
            AddSurprises(state, expedition, state.Random.NextInt(min, max + 1));
            // Szkło: ekipa zna też niespodzianki kolejnych planowanych dni.
            if (EquipmentRules.RevealsSurprises(expedition.Items))
                expedition.Foreseen.AddRange(PickSurprises(state, expedition,
                    (expedition.PlannedReturnDay - expedition.DepartureDay) * state.Config.SurprisesPerExtraDay));
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, target))
                expedition.Events.Add(new ExpeditionEventInstance(hazard, state.CurrentDay));
        }

        // Każdy kolejny dzień w labiryncie. Ekipa, która zawróciła, już tylko wraca.
        public static void RollExtraDayEvents(GameState state, Expedition expedition)
        {
            if (expedition.TurnedBack)
                return;
            int count = state.Config.SurprisesPerExtraDay;
            while (count > 0 && expedition.Foreseen.Count > 0)
            {
                expedition.Events.Add(Surprise(state, expedition.Foreseen[0]));
                expedition.Foreseen.RemoveAt(0);
                count--;
            }
            AddSurprises(state, expedition, count);
        }

        private static void AddSurprises(GameState state, Expedition expedition, int count)
        {
            foreach (ExpeditionEventDefinition picked in PickSurprises(state, expedition, count))
                expedition.Events.Add(Surprise(state, picked));
        }

        // Skrytka rzemieślnika od razu wie, co w niej leży, bo gracz widzi to przed wyborem.
        private static ExpeditionEventInstance Surprise(GameState state, ExpeditionEventDefinition definition)
        {
            return new ExpeditionEventInstance(definition, state.CurrentDay, null,
                SchematicRules.OffersSchematics(definition) ? SchematicSystem.RollOffers(state) : null);
        }

        // Niespodzianka nie powtarza się w tej samej wyprawie.
        private static List<ExpeditionEventDefinition> PickSurprises(GameState state, Expedition expedition, int count)
        {
            List<ExpeditionEventDefinition> candidates = ExpeditionEventRules.Surprises(state.Content, expedition.Mission);
            candidates.RemoveAll(candidate => Met(expedition, candidate) || expedition.Foreseen.Contains(candidate));
            if (!SchematicRules.CanFindStash(state))
                candidates.RemoveAll(SchematicRules.OffersSchematics);
            ThreatLevel threat = state.Labyrinth.Get(expedition.Target).Threat;
            return ExpeditionEventRules.PickWeighted(state.Random, candidates, threat, count);
        }

        private static bool Met(Expedition expedition, ExpeditionEventDefinition definition)
        {
            return expedition.Events.Exists(past => past.Definition == definition);
        }

        // Wybór gracza: płaci (osoba albo kości) i stosuje znany z góry skutek. Dozwolenie sprawdza ExpeditionEventRules.BlockReason.
        public static ExpeditionEventInstance Choose(GameState state, Expedition expedition, string optionId,
            IReadOnlyList<int> dice, int? memberId = null)
        {
            ExpeditionEventInstance instance = expedition.PendingEvent;
            ExpeditionOptionDefinition option = instance.Definition.FindOption(optionId);
            ExpeditionEffect effect = option.Effect;
            Resident actor = memberId.HasValue ? AssignmentRules.FindResident(state, memberId.Value) : null;
            bool woundsActor = actor != null && ExpeditionEventRules.WoundsActor(state, instance.Definition, option, actor);
            ExpeditionDiceSystem.Spend(expedition, dice);
            EquipmentSolution solution = option.NeedsEquipment ? EquipmentRules.Solver(expedition, option) : null;
            // Przedmiot działający całą drogę traci użycie dopiero po powrocie (ExpeditionSystem), każdy inny od razu.
            if (solution != null && !solution.Item.Definition.WorksWholeExpedition)
                solution.Item.Use();

            int partsBefore = expedition.PartFinds.Count;
            int? woundedId = null;
            Apply(state, expedition, instance, effect);
            // Ochraniacze: rana, która miała paść, nie pada.
            Resident victim = effect.WoundsMember ? PickVictim(state, expedition) : woundsActor ? actor : null;
            EquipmentItem shield = victim != null ? EquipmentRules.WoundShield(expedition.Items) : null;
            if (shield != null)
            {
                shield.Use();
            }
            else if (victim != null)
            {
                StatusSystem.Grant(state, victim, state.Content.FindStatus(StatusIds.Wounded), false);
                woundedId = victim.Id;
            }
            int? namedId = woundedId ?? instance.SubjectId ?? memberId;
            string outcome = shield != null && effect.WoundsMember
                ? $"{victim.Name}: ranie zapobiegl przedmiot {shield.Name}."
                : effect.Text.Replace(NamePlaceholder, MemberName(state, namedId));
            if (solution != null)
                outcome = outcome.Replace(ItemPlaceholder, solution.Item.Name);
            if (effect.FindParts > 0)
                outcome = outcome.Replace(PartPlaceholder, PartNames(state, expedition, partsBefore));
            Schematic schematic = instance.SchematicFor(effect);
            outcome = SchematicRules.Fill(state.Content, outcome, schematic);
            if (effect.GivesClue)
                outcome += " " + ClueWords.Sentence(state.Labyrinth, ClueSystem.FromTrail(state));
            if (woundsActor)
                outcome += shield != null ? $" {actor.Name} nie ma sil, ale ranie zapobiegl przedmiot {shield.Name}."
                    : $" {actor.Name} nie ma sil i odnosi rane.";
            instance.Resolve(option, outcome, woundedId, memberId, solution?.Item.Id, solution != null && solution.ByUpgrade);
            // Ekipa, która zawróciła, nie dojdzie do zdarzeń leżących dalej na drodze.
            if (expedition.TurnedBack)
                expedition.Events.RemoveAll(ahead => !ahead.IsResolved);
            string who = actor != null ? $" ({actor.Name})" : "";
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)}, {instance.Definition.Name}: {SchematicRules.Fill(state.Content, option.Label.ToLowerInvariant(), schematic)}{who}. {outcome}");
            int stress = actor != null ? ExpeditionEventRules.StressFor(option, actor) : 0;
            if (stress > 0)
                StressSystem.Apply(state, actor, StressReason.LabyrinthEvent, stress);

            // Rana ze zdarzenia losowego w trakcie misji: decyzja, co z rannym. Rana w drodze powrotnej
            // (Zapada noc) albo po zawróceniu niczego już nie zmienia w misji.
            if (woundedId.HasValue && instance.Definition.Kind == ExpeditionEventKind.Random && !expedition.TurnedBack)
            {
                ExpeditionEventDefinition wounded = state.Content.FindSystemEvent(ExpeditionEventKind.WoundedMember);
                if (wounded != null)
                {
                    int index = expedition.Events.IndexOf(instance);
                    expedition.Events.Insert(index + 1, new ExpeditionEventInstance(wounded, state.CurrentDay, woundedId));
                }
            }

            CheckArrival(state, expedition);
            return instance;
        }

        // Po zdarzeniach w drodze: Komora, brama na końcu ucieczki, a na koniec czy ekipa zdąży przed nocą.
        public static void CheckArrival(GameState state, Expedition expedition)
        {
            CheckChamberArrival(state, expedition);
            CheckFinalGate(state, expedition);
            CheckNightfall(state, expedition);
        }

        // Ostatnia przeszkoda ucieczki: w dniu dotarcia do Wyjścia, raz, po wszystkich innych zdarzeniach.
        private static void CheckFinalGate(GameState state, Expedition expedition)
        {
            if (expedition.Mission != MissionType.Escape || expedition.PendingEvent != null || expedition.TurnedBack
                || state.CurrentDay != expedition.ReturnDay)
                return;
            ExpeditionEventDefinition gate = state.Content.FindSystemEvent(ExpeditionEventKind.FinalGate);
            if (gate != null && !Met(expedition, gate))
                AddSystemEvent(state, expedition, gate);
        }

        private static void AddSystemEvent(GameState state, Expedition expedition, ExpeditionEventDefinition definition)
        {
            if (definition.UsesDice)
                ExpeditionDiceSystem.Roll(state, expedition);
            expedition.Events.Add(new ExpeditionEventInstance(definition, state.CurrentDay));
        }

        // Po zdarzeniach w drodze (GDD 8.1): ekipa, która nie zawróciła, dociera do celu. Gdy to Komora mechanizmu
        // z elementem ucieczki, decyzja: wyjąć element teraz za czas misji albo wrócić po niego później.
        // Raz na wyprawę; nie zastępuje misji (mapowanie i zbieranie w Komorze działają jak zwykle).
        private static void CheckChamberArrival(GameState state, Expedition expedition)
        {
            if (expedition.PendingEvent != null || expedition.TurnedBack)
                return;
            Sector target = state.Labyrinth.Get(expedition.Target);
            if (target.Location != SectorLocation.MechanismChamber || !target.HasEscapeElement)
                return;
            ExpeditionEventDefinition chamber = state.Content.FindSystemEvent(ExpeditionEventKind.MechanismChamber);
            if (chamber != null && !Met(expedition, chamber))
                AddSystemEvent(state, expedition, chamber);
        }

        // Po wszystkich decyzjach dnia powrotu: czy ekipa zdąży przed nocą.
        private static void CheckNightfall(GameState state, Expedition expedition)
        {
            if (expedition.PendingEvent != null || expedition.TurnedBack || state.CurrentDay != expedition.ReturnDay)
                return;
            if (expedition.TimeSpent <= ExpeditionRules.TimeBudget(state.Config, expedition))
                return;
            foreach (ExpeditionEventInstance past in expedition.Events)
            {
                if (past.Day == state.CurrentDay && past.Definition.Kind == ExpeditionEventKind.Nightfall)
                    return;
            }

            ExpeditionEventDefinition nightfall = state.Content.FindSystemEvent(ExpeditionEventKind.Nightfall);
            if (nightfall != null)
            {
                AddSystemEvent(state, expedition, nightfall);
                return;
            }
            expedition.ReturnDay++;
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {state.Labyrinth.LabelOf(expedition.Target)}: zabraklo czasu, ekipa nie wroci na noc.");
        }

        private static void Apply(GameState state, Expedition expedition, ExpeditionEventInstance instance, ExpeditionEffect effect)
        {
            for (int i = 0; i < effect.FindParts; i++)
            {
                string part = PartSystem.RandomPart(state);
                if (part != null)
                    expedition.PartFinds.Add(part);
            }
            Schematic schematic = instance.SchematicFor(effect);
            if (schematic != null)
                expedition.SchematicFinds.Add(schematic);
            if (effect.FindResource.HasValue)
                expedition.AddFind(effect.FindResource.Value, effect.FindAmount);
            expedition.TimeSpent = Math.Max(0, expedition.TimeSpent + effect.TimeCost);
            expedition.BonusLootPercent += effect.BonusLootPercent;
            if (effect.TurnBack)
                expedition.TurnedBack = true;
            if (effect.TakesElement)
                expedition.CarriesElement = true;
            if (effect.StaysNight)
                expedition.ReturnDay++;
            if (effect.WorsensWound)
                WorsenWound(state, expedition, instance.SubjectId);
        }

        // Losowa osoba z ekipy, która może zostać ranna, albo null.
        private static Resident PickVictim(GameState state, Expedition expedition)
        {
            StatusDefinition wound = state.Content.FindStatus(StatusIds.Wounded);
            if (wound == null)
                return null;
            var eligible = new List<Resident>();
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && StatusRules.CanReceive(state, member, wound, false))
                    eligible.Add(member);
            }
            return eligible.Count > 0 ? eligible[state.Random.NextInt(0, eligible.Count)] : null;
        }

        private static void WorsenWound(GameState state, Expedition expedition, int? subjectId)
        {
            StatusDefinition severe = state.Content.FindStatus(StatusIds.SevereWound);
            if (severe == null)
                return;
            foreach (int id in expedition.MemberIds)
            {
                if (subjectId.HasValue && id != subjectId.Value)
                    continue;
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && StatusSystem.Escalate(state, member, StatusIds.Wounded, severe))
                    return;
            }
        }

        private static string PartNames(GameState state, Expedition expedition, int from)
        {
            var names = new List<string>();
            for (int i = from; i < expedition.PartFinds.Count; i++)
                names.Add(state.Content.FindPart(expedition.PartFinds[i]).Name);
            return names.Count > 0 ? string.Join(", ", names) : "nic";
        }

        private static string MemberName(GameState state, int? id)
        {
            Resident member = id.HasValue ? AssignmentRules.FindResident(state, id.Value) : null;
            return member != null ? member.Name : "ktos z ekipy";
        }
    }
}
