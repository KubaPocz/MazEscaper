using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: skład dobrany do celu: najpierw osoby z cechami na zapowiedziane zagrożenia, potem wypoczęte i spokojne,
    /// których praca w osadzie mniej znaczy. Liczby to wagi wyboru (ROBOCZE).
    /// </summary>
    public class MatchedCrew : ICrewPolicy
    {
        private const double PerCoveredHazard = 30;
        private const double PerExpertise = 6;
        private const double PerStress = -0.6;
        private const double ProducerPenalty = -6;
        private const double TiredPenalty = -40;

        public string Name
        {
            get { return "dobrany sklad"; }
        }

        public List<int> Choose(GameState state, MissionType mission, Sector target, int size)
        {
            List<Resident> candidates = Available(state);
            if (candidates.Count < state.Config.MinCrewSize)
                return null;
            var hazards = new List<List<string>>();
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, target))
                hazards.Add(HazardRules.ExpertTraitIds(hazard));

            var crew = new List<int>();
            while (crew.Count < size && candidates.Count > 0)
            {
                Resident best = null;
                double bestScore = double.MinValue;
                foreach (Resident candidate in candidates)
                {
                    double score = Score(state, mission, candidate, hazards);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }
                crew.Add(best.Id);
                candidates.Remove(best);
                int covered = hazards.FindIndex(experts => experts.Exists(best.HasTrait));
                if (covered >= 0)
                    hazards.RemoveAt(covered);
            }
            return crew;
        }

        // Kto może iść także wtedy, gdy wyprawa potrwa z noclegiem.
        public static List<Resident> Available(GameState state)
        {
            int departure = state.CurrentDay + 1;
            int lastDay = departure + state.Config.ExpeditionDurationWithNightDays - 1;
            return state.Residents.FindAll(resident => ExpeditionRules.CanJoin(state, resident.Id, departure, lastDay));
        }

        private static double Score(GameState state, MissionType mission, Resident resident, List<List<string>> hazards)
        {
            double score = resident.Stress * PerStress;
            if (hazards.Exists(experts => experts.Exists(resident.HasTrait)))
                score += PerCoveredHazard;
            foreach (ExpeditionEventDefinition definition in ExpeditionEventRules.Candidates(state.Content, mission))
            {
                if (HazardRules.ExpertTraitIds(definition).Exists(resident.HasTrait))
                    score += PerExpertise / 2;
            }
            foreach (TraitDefinition trait in resident.Traits)
            {
                if (trait.FoodPipBonus > 0 || trait.WaterPipBonus > 0)
                    score += ProducerPenalty;
            }
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.RestDaysToRemove.HasValue)
                    score += TiredPenalty;
            }
            return Math.Max(score, -1000);
        }
    }
}
