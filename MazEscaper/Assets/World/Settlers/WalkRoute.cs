using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: marsz po łamanej: gdzie postać jest po przejściu kolejnego kawałka i w którą stronę idzie.
    /// Zmienia: tylko własny postęp. Używane przez: SettlerFigure.
    /// </summary>
    public class WalkRoute
    {
        private readonly List<Vector3> points;
        private int next = 1;

        public Vector3 Position { get; private set; }
        public Vector3 Direction { get; private set; }
        public bool Arrived => next >= points.Count;

        public WalkRoute(IEnumerable<Vector3> points)
        {
            this.points = new List<Vector3>(points);
            Position = this.points[0];
        }

        public void Advance(float distance)
        {
            while (!Arrived)
            {
                Vector3 step = points[next] - Position;
                float length = step.magnitude;
                if (length > 0)
                    Direction = step / length;
                if (distance < length)
                {
                    Position += Direction * distance;
                    return;
                }
                Position = points[next];
                distance -= length;
                next++;
            }
        }
    }
}
