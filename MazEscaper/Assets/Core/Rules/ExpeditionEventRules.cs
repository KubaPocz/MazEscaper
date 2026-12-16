using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czyste reguły zdarzeń na wyprawie (GDD 7.3, 7.4).
    /// - Candidates/Weight: które zdarzenia losowe pasują do misji i jak często (zagrożenie celu podbija wagę).
    /// - SuccessChance: szansa opcji z premią za cechę w ekipie; Level: niska/średnia/wysoka wg progów configu.
    /// - PendingDecision i BlockReason: na co czeka gra i czy wybór jest dozwolony.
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

        // null: opcja pewna. Premia za cechę liczy się raz, gdy ktokolwiek w ekipie ją ma.
        public static float? SuccessChance(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            if (!option.SuccessChance.HasValue)
                return null;
            float chance = option.SuccessChance.Value;
            if (option.BonusTraitId != null && TeamHasTrait(state, expedition, option.BonusTraitId))
                chance += option.BonusChance;
            chance -= StatusRules.ExpeditionChancePenaltyPercent(state, expedition.MemberIds) / 100f;
            return Math.Max(0f, Math.Min(1f, chance));
        }

        public static ChanceLevel Level(GameConfig config, float chance)
        {
            if (chance <= config.ChanceLevelLowMax)
                return ChanceLevel.Low;
            if (chance >= config.ChanceLevelHighMin)
                return ChanceLevel.High;
            return ChanceLevel.Medium;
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

        public static ExpeditionChoiceBlockReason BlockReason(GameState state, int expeditionId, string optionId)
        {
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId && !e.IsFinished);
            if (expedition == null)
                return ExpeditionChoiceBlockReason.UnknownExpedition;
            if (state.Phase == Phase.Evening)
                return ExpeditionChoiceBlockReason.NotDuringDay;
            ExpeditionEventInstance pending = expedition.PendingEvent;
            if (pending == null || !expedition.IsAwayOn(state.CurrentDay))
                return ExpeditionChoiceBlockReason.NoPendingDecision;
            if (pending.Definition.FindOption(optionId) == null)
                return ExpeditionChoiceBlockReason.UnknownOption;
            return ExpeditionChoiceBlockReason.None;
        }
    }
}
