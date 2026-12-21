using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zdarzenia w trakcie wyprawy (GDD 7.1-7.4).
    /// - Rano w dniu wymarszu: losuje 1-3 zdarzenia losowe pasujące do misji, bez powtórzeń, ważone zagrożeniem celu.
    /// - Choose: wybór gracza; opcja z szansą to rzut (premia za cechę w ekipie). Skutek zmienia czas misji,
    ///   rani członka ekipy, pogarsza ranę, dokłada łup, przerywa misję albo każe nocować.
    /// - Systemowe: rana ze zdarzenia losowego wywołuje "Ranny członek ekipy"; gdy po decyzjach czas misji
    ///   przekracza budżet dni do powrotu, "Zapada noc" (bez tej definicji w treści: nocleg automatycznie).
    /// Zmienia: Expedition (Events, TimeSpent, ReturnDay, TurnedBack, BonusLootPercent), statusy członków, EventLog.
    /// Używane przez: ExpeditionSystem.Morning, ResolveExpeditionEventCommand.
    /// </summary>
    public static class ExpeditionEventSystem
    {
        public const string NamePlaceholder = "{name}";

        public static void RollRandomEvents(GameState state, Expedition expedition)
        {
            List<ExpeditionEventDefinition> candidates = ExpeditionEventRules.Candidates(state.Content, expedition.Mission);
            if (candidates.Count == 0)
                return;

            GameConfig config = state.Config;
            int count = state.Random.NextInt(config.MinRandomEventsPerExpedition, config.MaxRandomEventsPerExpedition + 1);
            ThreatLevel threat = state.Labyrinth.Get(expedition.Target).Threat;
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                ExpeditionEventDefinition picked = PickWeighted(state.Random, candidates, threat);
                if (picked == null)
                    break;
                candidates.Remove(picked);
                expedition.Events.Add(new ExpeditionEventInstance(picked, state.CurrentDay));
            }
        }

        public static ExpeditionEventInstance Choose(GameState state, Expedition expedition, string optionId)
        {
            ExpeditionEventInstance instance = expedition.PendingEvent;
            ExpeditionOptionDefinition option = instance.Definition.FindOption(optionId);
            float? chance = ExpeditionEventRules.SuccessChance(state, expedition, option);
            bool success = !chance.HasValue || state.Random.Chance(chance.Value);
            ExpeditionEffect effect = success ? option.Success : option.Failure;

            int? frightenedId;
            int? woundedId = Apply(state, expedition, instance, effect, out frightenedId);
            int? namedId = woundedId ?? frightenedId ?? instance.SubjectId;
            string outcome = effect.Text.Replace(NamePlaceholder, MemberName(state, namedId));
            if (effect.RevealsTrail)
                outcome += " " + FollowTrail(state, expedition);
            instance.Resolve(option, success, outcome, woundedId);
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {expedition.Target.Label}, {instance.Definition.Name}: {option.Label.ToLowerInvariant()}. {outcome}");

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

            CheckChamberArrival(state, expedition);
            CheckNightfall(state, expedition);
            return instance;
        }

        // Po zdarzeniach w drodze (GDD 8.1): ekipa, która nie zawróciła, dociera do celu. Gdy to Komora mechanizmu
        // z elementem ucieczki, decyzja: wyjąć element teraz za czas misji albo wrócić po niego później.
        // Raz na wyprawę; nie zastępuje misji (mapowanie i zbieranie w Komorze działają jak zwykle).
        public static void CheckChamberArrival(GameState state, Expedition expedition)
        {
            if (expedition.PendingEvent != null || expedition.TurnedBack)
                return;
            Sector target = state.Labyrinth.Get(expedition.Target);
            if (target.Location != SectorLocation.MechanismChamber || !target.HasEscapeElement)
                return;
            ExpeditionEventDefinition chamber = state.Content.FindSystemEvent(ExpeditionEventKind.MechanismChamber);
            if (chamber == null)
                return;
            foreach (ExpeditionEventInstance past in expedition.Events)
            {
                if (past.Definition == chamber)
                    return;
            }
            expedition.Events.Add(new ExpeditionEventInstance(chamber, state.CurrentDay));
        }

        // Po wszystkich decyzjach dnia powrotu: czy ekipa zdąży przed nocą.
        public static void CheckNightfall(GameState state, Expedition expedition)
        {
            if (expedition.PendingEvent != null || expedition.TurnedBack || state.CurrentDay != expedition.ReturnDay)
                return;
            if (expedition.TimeSpent <= expedition.TimeBudgetDays * state.Config.MissionTimeBudget)
                return;
            foreach (ExpeditionEventInstance past in expedition.Events)
            {
                if (past.Day == state.CurrentDay && past.Definition.Kind == ExpeditionEventKind.Nightfall)
                    return;
            }

            ExpeditionEventDefinition nightfall = state.Content.FindSystemEvent(ExpeditionEventKind.Nightfall);
            if (nightfall != null)
            {
                expedition.Events.Add(new ExpeditionEventInstance(nightfall, state.CurrentDay));
                return;
            }
            expedition.ReturnDay++;
            state.EventLog.Add(state.CurrentDay, state.Phase,
                $"Wyprawa do {expedition.Target.Label}: zabraklo czasu, ekipa nie wroci na noc.");
        }

        // Zwraca id członka ekipy, który został ranny (albo null); frightenedId: kto dostał Strach.
        private static int? Apply(GameState state, Expedition expedition, ExpeditionEventInstance instance, ExpeditionEffect effect,
            out int? frightenedId)
        {
            frightenedId = effect.FrightensMember ? FrightenRandomMember(state, expedition) : null;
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
            return effect.WoundsMember ? WoundRandomMember(state, expedition) : null;
        }

        private static int? FrightenRandomMember(GameState state, Expedition expedition)
        {
            StatusDefinition fear = state.Content.FindStatus(StatusIds.Fear);
            if (fear == null)
                return null;
            var eligible = new List<Resident>();
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && StatusRules.CanReceive(state, member, fear, false))
                    eligible.Add(member);
            }
            if (eligible.Count == 0)
                return null;
            Resident victim = eligible[state.Random.NextInt(0, eligible.Count)];
            StatusSystem.Grant(state, victim, fear, false);
            return victim.Id;
        }

        // Ślad: mapuje następny nieznany sektor na prawdziwej drodze od celu wyprawy do celu etapu
        // i zwraca opis kierunku. Gdy cała droga jest znana, tylko kierunek.
        private static string FollowTrail(GameState state, Expedition expedition)
        {
            Sector goal = TrailRules.Goal(state);
            if (goal == null)
                return "";
            string what = goal.Location == SectorLocation.Exit ? "Wyjscie" : "Komora mechanizmu";
            state.TrailHints.Add(new TrailHint(state.CurrentDay, expedition.Target, goal.Location));
            int distance = TrailRules.Path(state.Labyrinth, expedition.Target, goal.Position).Count;
            string text = $"Slad: {what} lezy {TrailRules.DirectionText(expedition.Target, goal.Position)} stad, ok. {distance} przejsc.";
            List<Sector> revealed = TrailRules.SectorsToReveal(state.Labyrinth, goal.Position, expedition.Target);
            if (revealed.Count == 0)
                return text;
            foreach (Sector sector in revealed)
                sector.State = SectorState.Mapped;
            return text + $" Ekipa rozpoznala droge przez {revealed[revealed.Count - 1].Label}.";
        }

        private static int? WoundRandomMember(GameState state, Expedition expedition)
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
            if (eligible.Count == 0)
                return null;
            Resident victim = eligible[state.Random.NextInt(0, eligible.Count)];
            StatusSystem.Grant(state, victim, wound, false);
            return victim.Id;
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

        private static ExpeditionEventDefinition PickWeighted(IRandom random, List<ExpeditionEventDefinition> candidates,
            ThreatLevel threat)
        {
            int total = 0;
            foreach (ExpeditionEventDefinition candidate in candidates)
                total += ExpeditionEventRules.Weight(candidate, threat);
            if (total <= 0)
                return null;
            int roll = random.NextInt(0, total);
            foreach (ExpeditionEventDefinition candidate in candidates)
            {
                roll -= ExpeditionEventRules.Weight(candidate, threat);
                if (roll < 0)
                    return candidate;
            }
            return null;
        }

        private static string MemberName(GameState state, int? id)
        {
            Resident member = id.HasValue ? AssignmentRules.FindResident(state, id.Value) : null;
            return member != null ? member.Name : "ktos z ekipy";
        }
    }
}
