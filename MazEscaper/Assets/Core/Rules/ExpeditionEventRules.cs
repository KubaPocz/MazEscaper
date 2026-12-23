using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły zdarzeń na wyprawie (GDD 7.3, 7.4).
    /// - Candidates/Weight: które zdarzenia losowe pasują do misji i jak często (zagrożenie celu podbija wagę).
    /// - EventCount: ile zdarzeń czeka na misji (gracz widzi zakres przed wymarszem).
    /// - AbleMembers, StressFor, SuggestMember: kto może się zająć opcją i ile go to kosztuje.
    /// - PendingDecision, OptionBlockReason i BlockReason: na co czeka gra i czy wybór (z tą osobą i kośćmi) jest dozwolony.
    /// Używane przez: ExpeditionEventSystem, ResolveExpeditionEventCommand, PhaseRules, UI.
    /// </summary>
    public static class ExpeditionEventRules
    {
        public static bool Matches(ExpeditionEventDefinition definition, MissionType mission)
        {
            if (definition.Kind != ExpeditionEventKind.Random)
                return false;
            switch (definition.Condition)
            {
                case ExpeditionEventCondition.MappingMission:
                    return mission == MissionType.Mapping;
                case ExpeditionEventCondition.GatheringMission:
                    return mission == MissionType.Gathering;
                case ExpeditionEventCondition.ReturningMission:
                    return mission != MissionType.Escape;
                case ExpeditionEventCondition.EscapeMission:
                    return mission == MissionType.Escape;
                default:
                    return true;
            }
        }

        public static List<ExpeditionEventDefinition> Candidates(GameContent content, MissionType mission)
        {
            var candidates = new List<ExpeditionEventDefinition>();
            foreach (ExpeditionEventDefinition definition in content.ExpeditionEvents)
            {
                if (Matches(definition, mission))
                    candidates.Add(definition);
            }
            return candidates;
        }

        // Niespodzianki: to, czego gracz nie zna przed wymarszem. Zagrożeń tu nie ma, bo te są zawsze zapowiedziane.
        public static List<ExpeditionEventDefinition> Surprises(GameContent content, MissionType mission)
        {
            List<ExpeditionEventDefinition> surprises = Candidates(content, mission);
            surprises.RemoveAll(HazardRules.IsHazard);
            return surprises;
        }

        public static int Weight(ExpeditionEventDefinition definition, ThreatLevel threat)
        {
            return definition.Weight + definition.WeightPerThreat * ((int)threat - 1);
        }

        // Losuje do count różnych definicji, ważonych zagrożeniem; wybrane znikają z listy kandydatów.
        public static List<ExpeditionEventDefinition> PickWeighted(IRandom random, List<ExpeditionEventDefinition> candidates,
            ThreatLevel threat, int count)
        {
            var picked = new List<ExpeditionEventDefinition>();
            while (picked.Count < count)
            {
                int total = 0;
                foreach (ExpeditionEventDefinition candidate in candidates)
                    total += Weight(candidate, threat);
                if (total <= 0)
                    break;
                int roll = random.NextInt(0, total);
                foreach (ExpeditionEventDefinition candidate in candidates)
                {
                    roll -= Weight(candidate, threat);
                    if (roll >= 0)
                        continue;
                    picked.Add(candidate);
                    candidates.Remove(candidate);
                    break;
                }
            }
            return picked;
        }

        // Ile zdarzeń (bez systemowych) spotka wyprawę trwającą days dni: wszystkie zapowiedziane zagrożenia, niespodzianki
        // misji i stała liczba niespodzianek za każdy kolejny dzień. Niespodzianki się nie powtarzają, więc nie więcej, niż ich jest.
        public static void EventCount(GameState state, MissionType mission, Sector target, int days, out int min, out int max)
        {
            DepartureSurprises(state.Config, mission, out min, out max);
            int hazards = HazardRules.Of(state.Content, target).Count;
            int extra = (days - 1) * state.Config.SurprisesPerExtraDay;
            int available = Surprises(state.Content, mission).Count;
            min = hazards + System.Math.Min(available, min + extra);
            max = hazards + System.Math.Min(available, max + extra);
        }

        public static void DepartureSurprises(GameConfig config, MissionType mission, out int min, out int max)
        {
            switch (mission)
            {
                case MissionType.Escape:
                    min = max = config.EscapeSurprises;
                    break;
                case MissionType.Mapping:
                    min = config.MappingSurprisesMin;
                    max = config.MappingSurprisesMax;
                    break;
                default:
                    min = config.GatheringSurprisesMin;
                    max = config.GatheringSurprisesMax;
                    break;
            }
        }

        public static bool TeamHasTrait(GameState state, Expedition expedition, string traitId)
        {
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && member.HasTrait(traitId))
                    return true;
            }
            return false;
        }

        // Wyprawa z decyzją do podjęcia dziś (pierwsza, jeśli jest kilka) albo null.
        public static Expedition PendingDecision(GameState state)
        {
            foreach (Expedition expedition in state.Expeditions)
            {
                if (!expedition.IsFinished && expedition.IsAwayOn(state.CurrentDay) && expedition.PendingEvent != null)
                    return expedition;
            }
            return null;
        }

        // Żywi członkowie ekipy.
        public static int CrewSize(GameState state, Expedition expedition)
        {
            int count = 0;
            foreach (int id in expedition.MemberIds)
            {
                if (AssignmentRules.FindResident(state, id) != null)
                    count++;
            }
            return count;
        }

        // Czy ta osoba zna się na tym, co robi opcja (cecha), więc nie dostaje stresu.
        public static bool IsExpert(ExpeditionOptionDefinition option, Resident resident)
        {
            return option.NeedsMember && resident.HasTrait(option.TraitId);
        }

        public static int StressFor(ExpeditionOptionDefinition option, Resident resident)
        {
            return IsExpert(option, resident) ? 0 : option.Stress;
        }

        // Kto może się zająć tą opcją w czekającym zdarzeniu: żywy, jeszcze nic nie robił na tej wyprawie, nie jest tym,
        // komu trzeba pomóc, a opcja specjalisty wymaga cechy.
        public static List<Resident> AbleMembers(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            var able = new List<Resident>();
            if (!option.NeedsMember)
                return able;
            int? subject = expedition.PendingEvent != null ? expedition.PendingEvent.SubjectId : null;
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && id != subject && !expedition.HasActed(id) && (!option.ExpertOnly || IsExpert(option, member)))
                    able.Add(member);
            }
            return able;
        }

        // Czy ta osoba przypłaci opcję raną: zmęczona albo mocno zestresowana bierze na siebie zagrożenie, na którym się nie zna.
        // Skutek jest pewny i znany przed wyborem. pending: zdarzenie, którego dotyczy opcja.
        public static bool WoundsActor(GameState state, ExpeditionEventDefinition pending, ExpeditionOptionDefinition option, Resident resident)
        {
            if (!option.NeedsMember || !HazardRules.IsHazard(pending) || HazardRules.ExpertTraitIds(pending).Exists(resident.HasTrait)
                || !StressRules.IsStrained(state.Config, resident))
                return false;
            StatusDefinition wound = state.Content.FindStatus(StatusIds.Wounded);
            return wound != null && StatusRules.CanReceive(state, resident, wound, false);
        }

        // Podpowiedź: kto zrobi to najtaniej (specjalista, potem ktoś, kto nie odniesie rany, potem najmniej zestresowany) albo null.
        public static Resident SuggestMember(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            Resident best = null;
            foreach (Resident member in AbleMembers(state, expedition, option))
            {
                if (best == null || IsCheaper(state, expedition, option, member, best))
                    best = member;
            }
            return best;
        }

        private static bool IsCheaper(GameState state, Expedition expedition, ExpeditionOptionDefinition option, Resident a, Resident b)
        {
            if (StressFor(option, a) != StressFor(option, b))
                return StressFor(option, a) < StressFor(option, b);
            ExpeditionEventDefinition pending = expedition.PendingEvent?.Definition;
            bool woundsA = pending != null && WoundsActor(state, pending, option, a);
            bool woundsB = pending != null && WoundsActor(state, pending, option, b);
            return woundsA != woundsB ? woundsB : a.Stress < b.Stress;
        }

        // Czy ekipa może w ogóle wybrać tę opcję: ma ludzi, przedmiot i kości (bez wskazywania, kto i które kości).
        public static ExpeditionChoiceBlockReason OptionBlockReason(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            if (CrewSize(state, expedition) < option.MinCrew)
                return ExpeditionChoiceBlockReason.CrewTooSmall;
            if (option.EquipmentId != null && !HasEquipment(expedition, option.EquipmentId))
                return ExpeditionChoiceBlockReason.EquipmentMissing;
            if (option.NeedsMember && AbleMembers(state, expedition, option).Count == 0)
                return ExpeditionChoiceBlockReason.NobodyCanDoIt;
            return ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option)) == null
                ? ExpeditionChoiceBlockReason.DiceNotEnough
                : ExpeditionChoiceBlockReason.None;
        }

        // Ekipa zabrała ten przedmiot i jeszcze go nie zużyła.
        public static bool HasEquipment(Expedition expedition, string equipmentId)
        {
            foreach (string id in expedition.EquipmentIds)
            {
                if (id == equipmentId)
                    return !expedition.HasUsed(equipmentId);
            }
            return false;
        }

        // dice: indeksy kości z puli, które gracz wydaje (null albo puste: żadna); memberId: kto się tym zajmie.
        public static ExpeditionChoiceBlockReason BlockReason(GameState state, int expeditionId, string optionId,
            IReadOnlyList<int> dice = null, int? memberId = null)
        {
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId && !e.IsFinished);
            if (expedition == null)
                return ExpeditionChoiceBlockReason.UnknownExpedition;
            if (state.Phase == Phase.Evening)
                return ExpeditionChoiceBlockReason.NotDuringDay;
            ExpeditionEventInstance pending = expedition.PendingEvent;
            if (pending == null || !expedition.IsAwayOn(state.CurrentDay))
                return ExpeditionChoiceBlockReason.NoPendingDecision;
            ExpeditionOptionDefinition option = pending.Definition.FindOption(optionId);
            if (option == null)
                return ExpeditionChoiceBlockReason.UnknownOption;
            ExpeditionChoiceBlockReason possible = OptionBlockReason(state, expedition, option);
            if (possible != ExpeditionChoiceBlockReason.None && possible != ExpeditionChoiceBlockReason.DiceNotEnough)
                return possible;
            if (option.NeedsMember && !memberId.HasValue)
                return ExpeditionChoiceBlockReason.MemberNotChosen;
            if (option.NeedsMember != memberId.HasValue
                || (memberId.HasValue && !AbleMembers(state, expedition, option).Exists(member => member.Id == memberId.Value)))
                return ExpeditionChoiceBlockReason.MemberCannotDoIt;
            List<int> values = ExpeditionDiceRules.Values(expedition.Dice, dice);
            if (values == null)
                return ExpeditionChoiceBlockReason.InvalidDice;
            return ExpeditionDiceRules.Requirement(state, expedition, option).IsMetBy(values)
                ? ExpeditionChoiceBlockReason.None
                : ExpeditionChoiceBlockReason.DiceNotEnough;
        }
    }
}
