using System.Collections.Generic;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: droga ekipy w metrach świata: gdzie jest dane miejsce drogi (miara ExpeditionStop.Part: 0 brama, 1 cel, 2 znowu brama)
    /// i którędy się do niego dochodzi. Zmienia: nic. Używane przez: ExpeditionCrewView.
    /// </summary>
    public class CrewRoute
    {
        private readonly List<Vector3> points;
        private readonly float length;

        // points: od bramy osady do celu.
        public CrewRoute(IEnumerable<Vector3> points)
        {
            this.points = new List<Vector3>(points);
            for (int i = 1; i < this.points.Count; i++)
                length += Vector3.Distance(this.points[i - 1], this.points[i]);
        }

        public Vector3 At(float part)
        {
            return AtDistance(DistanceOf(part));
        }

        /// <summary>W którą stronę idzie ekipa: do celu albo z powrotem.</summary>
        public Vector3 DirectionAt(float part)
        {
            float distance = DistanceOf(part);
            float walked = 0;
            Vector3 direction = Vector3.forward;
            for (int i = 1; i < points.Count; i++)
            {
                float step = Vector3.Distance(points[i - 1], points[i]);
                if (step <= 0)
                    continue;
                direction = (points[i] - points[i - 1]) / step;
                walked += step;
                if (walked >= distance)
                    break;
            }
            return IsReturn(part) ? -direction : direction;
        }

        /// <summary>Ostatnie metry marszu do danego miejsca, z zakrętami po drodze. Nie zaczyna się przed bramą.</summary>
        public List<Vector3> Approach(float part, float meters)
        {
            float end = DistanceOf(part);
            float start = Mathf.Clamp(IsReturn(part) ? end + meters : end - meters, 0, length);
            var path = new List<Vector3> { AtDistance(start) };
            float walked = 0;
            for (int i = 1; i < points.Count - 1; i++)
            {
                walked += Vector3.Distance(points[i - 1], points[i]);
                if (walked > Mathf.Min(start, end) && walked < Mathf.Max(start, end))
                    path.Insert(IsReturn(part) ? 1 : path.Count, points[i]);
            }
            path.Add(AtDistance(end));
            return path;
        }

        private static bool IsReturn(float part)
        {
            return part > ExpeditionStops.Target;
        }

        private float DistanceOf(float part)
        {
            return Mathf.Clamp01(IsReturn(part) ? ExpeditionStops.Home - part : part) * length;
        }

        private Vector3 AtDistance(float distance)
        {
            for (int i = 1; i < points.Count; i++)
            {
                float step = Vector3.Distance(points[i - 1], points[i]);
                if (distance <= step)
                    return Vector3.MoveTowards(points[i - 1], points[i], distance);
                distance -= step;
            }
            return points[points.Count - 1];
        }
    }
}
