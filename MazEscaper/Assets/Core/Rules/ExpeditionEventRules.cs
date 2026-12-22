using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły zdarzeń na wyprawie (GDD 7.3, 7.4).
    /// - Candidates/Weight: które zdarzenia losowe pasują do misji i jak często (zagrożenie celu podbija wagę).
    /// - PendingDecision, OptionBlockReason i BlockReason: na co czeka gra i czy wybór (z tymi kośćmi) jest dozwolony.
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

        public static int Weight(ExpeditionEventDefinition definition, ThreatLevel threat)
        {
            return definition.Weight + definition.WeightPerThreat * ((int)threat - 1);
        }

        public static bool TeamHasTrait(GameState state, Expedition expedition, string traitId)
        {
            foreach (int id in expedition.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && member.Trait != null && member.Trait.Id == traitId)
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

        // Czy ekipa może w ogóle wybrać tę opcję: wystarczy ludzi i kości w puli (bez wskazywania, które kości).
        public static ExpeditionChoiceBlockReason OptionBlockReason(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            if (CrewSize(state, expedition) < option.MinCrew)
                return ExpeditionChoiceBlockReason.CrewTooSmall;
            return ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option)) == null
                ? ExpeditionChoiceBlockReason.DiceNotEnough
                : ExpeditionChoiceBlockReason.None;
        }

        // dice: indeksy kości z puli, które gracz wydaje (null albo puste: żadna).
        public static ExpeditionChoiceBlockReason BlockReason(GameState state, int expeditionId, string optionId, IReadOnlyList<int> dice = null)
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
            if (CrewSize(state, expedition) < option.MinCrew)
                return ExpeditionChoiceBlockReason.CrewTooSmall;
            List<int> values = ExpeditionDiceRules.Values(expedition.Dice, dice);
            if (values == null)
                return ExpeditionChoiceBlockReason.InvalidDice;
            return ExpeditionDiceRules.Requirement(state, expedition, option).IsMetBy(values)
                ? ExpeditionChoiceBlockReason.None
                : ExpeditionChoiceBlockReason.DiceNotEnough;
        }
    }
}
