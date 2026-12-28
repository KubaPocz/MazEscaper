using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: rachunek ustawienia tabliczek osób po bokach ekranu: kto po której stronie i jak wysoko,
    /// żeby nie zachodziły na siebie, a linie do postaci się nie krzyżowały.
    /// Zmienia: nic (czyste funkcje). Używane przez: StartScreenView.
    /// </summary>
    public static class TagColumn
    {
        /// <summary>
        /// Numery osób po lewej stronie: te na lewo od środka ekranu, ale na żadnej stronie więcej niż połowa (w górę).
        /// </summary>
        public static HashSet<int> LeftOf(IReadOnlyList<float> x, float middle)
        {
            var order = new List<int>();
            for (int i = 0; i < x.Count; i++)
                order.Add(i);
            order.Sort((a, b) => x[a].CompareTo(x[b]));
            int most = (x.Count + 1) / 2;
            int left = Mathf.Clamp(order.FindAll(i => x[i] < middle).Count, x.Count - most, most);
            return new HashSet<int>(order.GetRange(0, left));
        }

        /// <summary>
        /// Środki tabliczek w pionie (w górę rośnie), możliwie blisko głów. heads: od najwyższej do najniższej.
        /// Gdy wszystkie się nie mieszczą, ważniejszy jest dolny brzeg: pod nim jest panel.
        /// </summary>
        public static List<float> Place(IReadOnlyList<float> heads, IReadOnlyList<float> heights, float gap, float bottom, float top)
        {
            var centers = new List<float>();
            float limit = top;
            for (int i = 0; i < heads.Count; i++)
            {
                centers.Add(Mathf.Min(heads[i], limit - heights[i] / 2));
                limit = centers[i] - heights[i] / 2 - gap;
            }
            limit = bottom;
            for (int i = heads.Count - 1; i >= 0; i--)
            {
                centers[i] = Mathf.Max(centers[i], limit + heights[i] / 2);
                limit = centers[i] + heights[i] / 2 + gap;
            }
            return centers;
        }
    }
}
