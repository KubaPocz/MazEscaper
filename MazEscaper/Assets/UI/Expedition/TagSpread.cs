using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: rozsuwa tabliczki, które zaszłyby na siebie nad stojącymi blisko postaciami: wyższa jedzie w górę.
    /// Zmienia: nic (czyste funkcje). Używane przez: ExpeditionDecisionView.
    /// </summary>
    public static class TagSpread
    {
        // anchors: środek dolnego brzegu każdej tabliczki. Zwraca je w tej samej kolejności, już rozsunięte.
        public static List<Vector2> Apart(IReadOnlyList<Vector2> anchors, Vector2 size, float gap)
        {
            var result = new List<Vector2>(anchors);
            var order = new List<int>();
            for (int i = 0; i < anchors.Count; i++)
                order.Add(i);
            order.Sort((a, b) => anchors[a].y.CompareTo(anchors[b].y));
            var placed = new List<Vector2>();
            foreach (int index in order)
            {
                // Ustawione idą od najniższej, a następna może tylko pojechać wyżej, więc wystarczy jedno przejście.
                Vector2 tag = anchors[index];
                foreach (Vector2 lower in placed)
                {
                    if (Mathf.Abs(tag.x - lower.x) < size.x + gap && tag.y < lower.y + size.y + gap && tag.y > lower.y - size.y - gap)
                        tag.y = lower.y + size.y + gap;
                }
                result[index] = tag;
                placed.Insert(placed.FindLastIndex(lower => lower.y <= tag.y) + 1, tag);
            }
            return result;
        }
    }
}
