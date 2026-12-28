using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: gracz bez planu (dolna granica do balansu): każdy punkt na losowy dozwolony cel, wieczorem
    /// czasem losowa wyprawa (losowy cel, misja i ekipa), w labiryncie losowa opcja. Wykonuje tylko dozwolone
    /// komendy, więc pokazuje, ile daje sama gra bez decyzji. Balans: taki gracz ma prawie zawsze przegrywać.
    /// Własna losowość z seeda gry (inny strumień niż gra), więc gra jest powtarzalna.
    /// </summary>
    public class RandomBot : IBot
    {
        public const float ExpeditionChance = 0.5f;
        private const int SeedSalt = 0x5EED;

        private readonly IRandom random;

        public RandomBot(int seed)
        {
            random = new SeededRandom(seed ^ SeedSalt);
        }

        public string Name
        {
            get { return "RandomBot"; }
        }

        public IEnumerable<ICommand> Commands(GameState state)
        {
            if (state.StartingKits.Count > 0)
                yield return new ChooseStartingKitCommand(state.StartingKits[random.NextInt(0, state.StartingKits.Count)]);

            Expedition waiting;
            while ((waiting = ExpeditionEventRules.PendingDecision(state)) != null)
            {
                var options = new List<ExpeditionOptionDefinition>();
                foreach (ExpeditionOptionDefinition candidate in waiting.PendingEvent.Definition.Options)
                {
                    if (ExpeditionEventRules.OptionBlockReason(state, waiting, candidate) == ExpeditionChoiceBlockReason.None)
                        options.Add(candidate);
                }
                ExpeditionOptionDefinition option = options[random.NextInt(0, options.Count)];
                List<Resident> able = ExpeditionEventRules.AbleMembers(state, waiting, option);
                yield return new ResolveExpeditionEventCommand(waiting.Id, option.Id,
                    ExpeditionDiceRules.Suggest(waiting.Dice, ExpeditionDiceRules.Requirement(state, waiting, option)),
                    able.Count > 0 ? able[random.NextInt(0, able.Count)].Id : (int?)null);
            }

            if (state.Phase == Phase.Day)
            {
                foreach (Resident resident in ExpeditionRules.AtHome(state))
                {
                    List<(int die, string target)> moves;
                    while ((moves = Allowed(state, resident.Id)).Count > 0)
                    {
                        (int die, string target) = moves[random.NextInt(0, moves.Count)];
                        yield return new AssignDieCommand(resident.Id, die, target);
                    }
                }
            }
            else if (state.Phase == Phase.Evening && random.Chance(ExpeditionChance))
            {
                ExpeditionPlan plan = RandomPlan(state);
                if (plan != null && ExpeditionRules.Estimate(state, plan).CanSend)
                    yield return new PlanExpeditionCommand(plan);
            }
        }

        // Wszystkie dozwolone pary (wolna kość, cel).
        private static List<(int die, string target)> Allowed(GameState state, int residentId)
        {
            var allowed = new List<(int die, string target)>();
            foreach (string target in AssignmentRules.TargetsToday(state))
            {
                foreach (int die in DiceRules.FreeDice(state, residentId))
                {
                    if (AssignmentRules.CanAssign(state, residentId, die, target))
                        allowed.Add((die, target));
                }
            }
            return allowed;
        }

        private ExpeditionPlan RandomPlan(GameState state)
        {
            var reachable = new List<Sector>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!sector.IsBase && LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Id).HasValue)
                    reachable.Add(sector);
            }
            if (reachable.Count == 0)
                return null;
            Sector target = reachable[random.NextInt(0, reachable.Count)];
            MissionType mission = ExpeditionRules.DefaultMission(state, target);
            if (mission == MissionType.Escape)
                return new ExpeditionPlan(mission, target.Id, EscapeRules.Crew(state), random.Chance(0.5f));

            var candidates = new List<int>();
            int departure = state.CurrentDay + 1;
            foreach (Resident resident in state.Residents)
            {
                if (ExpeditionRules.CanJoin(state, resident.Id, departure, departure + state.Config.ExpeditionDurationWithNightDays - 1))
                    candidates.Add(resident.Id);
            }
            int size = random.NextInt(state.Config.MinCrewSize, state.Config.MaxCrewSize + 1);
            if (candidates.Count < size)
                return null;
            var crew = new List<int>();
            for (int i = 0; i < size; i++)
            {
                int index = random.NextInt(0, candidates.Count);
                crew.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            return new ExpeditionPlan(mission, target.Id, crew, random.Chance(0.5f));
        }
    }
}
