using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: gracz, który zawsze wysyła tę samą parę (do balansu: ma wygrywać wyraźnie rzadziej niż MatchedCrew).
    /// Para to osoby, bez których osada traci najmniej (bez cech produkcyjnych, przy remisie niższe id).
    /// Gdy ktoś z pary nie może iść, czeka; po śmierci zastępuje go następna osoba.
    /// </summary>
    public class FixedPairCrew : ICrewPolicy
    {
        public string Name
        {
            get { return "stala para"; }
        }

        public List<int> Choose(GameState state, MissionType mission, Sector target, int size)
        {
            var order = new List<Resident>(state.Residents);
            order.Sort((a, b) => IsProducer(a) != IsProducer(b) ? IsProducer(a).CompareTo(IsProducer(b)) : a.Id.CompareTo(b.Id));
            int pair = state.Config.MinCrewSize;
            if (order.Count < pair)
                return null;
            List<Resident> available = MatchedCrew.Available(state);
            var crew = new List<int>();
            foreach (Resident resident in order.GetRange(0, pair))
            {
                if (!available.Contains(resident))
                    return null;
                crew.Add(resident.Id);
            }
            return crew;
        }

        private static bool IsProducer(Resident resident)
        {
            foreach (TraitDefinition trait in resident.Traits)
            {
                if (trait.FoodPipBonus > 0 || trait.WaterPipBonus > 0)
                    return true;
            }
            return false;
        }
    }
}
