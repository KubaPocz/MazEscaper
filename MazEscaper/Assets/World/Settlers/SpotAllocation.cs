using System.Collections.Generic;

namespace World
{
    /// <summary>
    /// Rola: kto zajmuje który punkt. Osoba zostaje na swoim, dopóki pasuje; nowa dostaje pierwszy wolny,
    /// a gdy wolnych nie ma, ten z najmniejszą liczbą osób. Zmienia: tylko własny podział.
    /// Używane przez: SettlersView.
    /// </summary>
    public class SpotAllocation
    {
        private readonly Dictionary<int, int> spots = new Dictionary<int, int>();

        // fitting: numery punktów pasujących do zajęcia, w kolejności pierwszeństwa. -1, gdy nie pasuje żaden.
        public int Take(int residentId, IReadOnlyList<int> fitting)
        {
            if (spots.TryGetValue(residentId, out int current) && Contains(fitting, current))
                return current;
            spots.Remove(residentId);
            int best = -1;
            int bestUsers = int.MaxValue;
            foreach (int spot in fitting)
            {
                int users = UsersOf(spot);
                if (users >= bestUsers)
                    continue;
                best = spot;
                bestUsers = users;
            }
            if (best >= 0)
                spots[residentId] = best;
            return best;
        }

        public void Release(int residentId)
        {
            spots.Remove(residentId);
        }

        private int UsersOf(int spot)
        {
            int users = 0;
            foreach (int taken in spots.Values)
            {
                if (taken == spot)
                    users++;
            }
            return users;
        }

        private static bool Contains(IReadOnlyList<int> spots, int wanted)
        {
            foreach (int spot in spots)
            {
                if (spot == wanted)
                    return true;
            }
            return false;
        }
    }
}
