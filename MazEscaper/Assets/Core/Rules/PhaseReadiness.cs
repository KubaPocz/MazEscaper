using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: czy gracz zrobił w tej fazie to, co zalecane, zanim pójdzie dalej (GDD 10.1). To nie blokada
    /// (tę daje PhaseRules), tylko podpowiedź: przycisk fazy świeci się, gdy nic nie zostało, a w przeciwnym
    /// razie interfejs pyta "Na pewno?".
    /// - Dzień: ktoś w osadzie ma wolne kości, które może jeszcze gdzieś położyć.
    /// - Wieczór: można wysłać wyprawę, a żadna nie jest zaplanowana.
    /// Używane przez: UI (przycisk fazy, okno potwierdzenia), bot.
    /// </summary>
    public static class PhaseReadiness
    {
        public static List<PhaseTodo> Pending(GameState state)
        {
            var todos = new List<PhaseTodo>();
            if (state.IsOver)
                return todos;
            if (state.Phase == Phase.Day && ResidentsWithUnspentDice(state).Count > 0)
                todos.Add(PhaseTodo.UnspentDice);
            if (state.Phase == Phase.Evening && CanPlanAnyExpedition(state))
                todos.Add(PhaseTodo.ExpeditionNotPlanned);
            return todos;
        }

        public static bool IsReady(GameState state)
        {
            return Pending(state).Count == 0;
        }

        // Mieszkańcy z wolnymi kośćmi, które da się dziś gdzieś położyć (kość, której nie można
        // nigdzie dać, np. przy Silnym zmęczeniu po odpoczynku, nie jest zaległością).
        public static List<Resident> ResidentsWithUnspentDice(GameState state)
        {
            var result = new List<Resident>();
            if (state.Phase != Phase.Day)
                return result;
            List<string> targets = AssignmentRules.TargetsToday(state);
            foreach (Resident resident in state.Residents)
            {
                if (AssignmentRules.FreeDiceCount(state, resident.Id) == 0)
                    continue;
                foreach (string target in targets)
                {
                    if (AssignmentRules.CanAssignAny(state, resident.Id, target))
                    {
                        result.Add(resident);
                        break;
                    }
                }
            }
            return result;
        }

        // Czy da się dziś wieczorem wysłać jakąkolwiek wyprawę: najmniejsza ekipa z osób, które mogą iść,
        // do któregokolwiek sektora (domyślna misja sektora) przechodzi pełną ocenę wyprawy.
        public static bool CanPlanAnyExpedition(GameState state)
        {
            if (state.Phase != Phase.Evening || ExpeditionRules.FindActive(state) != null)
                return false;
            int departure = state.CurrentDay + 1;
            var crew = new List<int>();
            foreach (Resident resident in state.Residents)
            {
                if (crew.Count < state.Config.MinCrewSize && ExpeditionRules.CanJoin(state, resident.Id, departure, departure))
                    crew.Add(resident.Id);
            }
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (sector.IsBase)
                    continue;
                MissionType mission = ExpeditionRules.DefaultMission(state, sector);
                var plan = new ExpeditionPlan(mission, sector.Position, mission == MissionType.Escape ? EscapeRules.Crew(state) : crew);
                if (ExpeditionRules.Estimate(state, plan).CanSend)
                    return true;
            }
            return false;
        }
    }
}
