using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace World
{
    /// <summary>
    /// Rola: postać jednej osoby: dochodzi do swojego punktu, omijając budynki, i robi tam to, co punkt każe.
    /// Tylko pokazuje: gra nigdy nie czeka, aż postać dojdzie.
    /// Zmienia: tylko własny model. Używane przez: SettlersView.
    /// </summary>
    public class SettlerFigure : MonoBehaviour
    {
        // Jak daleko od punktu szukać miejsca, po którym da się chodzić (ławka albo wnętrze budynku leżą poza siatką).
        private const float NavSearchRadius = 4;

        // Od kości głowy do jej czubka, dla postaci w skali 1.
        private const float HeadTop = 0.2f;

        private SettlerBody body;
        private float pace;
        private SettlerSpot spot;
        private Vector3 spotPosition;
        private WalkRoute route;
        private SettlerGait gait;

        public Vector3 HeadPosition => body.HeadPosition + Vector3.up * (HeadTop * transform.localScale.y);

        // walkPace: ile razy szybciej od zwykłego spaceru.
        public void Setup(GameObject modelPrefab, RuntimeAnimatorController controller, IReadOnlyList<SettlerTool> toolPrefabs, float walkPace)
        {
            pace = walkPace;
            body = new SettlerBody(transform, modelPrefab, controller, toolPrefabs);
        }

        // Od razu na miejscu: początek gry i wczytany zapis.
        public void PlaceAt(SettlerSpot target)
        {
            SetSpot(target);
            Arrive(0);
        }

        // Zaczyna marsz z podanego miejsca, a nie stąd, gdzie teraz stoi.
        public void WalkFrom(Vector3 start, SettlerSpot target, SettlerGait newGait)
        {
            gait = newGait;
            transform.position = start;
            StartWalk(target);
        }

        public void GoTo(SettlerSpot target, SettlerGait newGait)
        {
            bool gaitChanged = gait != newGait;
            gait = newGait;
            // Punkt przy placu budowy przesuwa się razem z nim.
            if (target != spot || target.transform.position != spotPosition)
                StartWalk(target);
            else if (route != null && gaitChanged)
                body.Walk(gait, pace);
        }

        private void StartWalk(SettlerSpot target)
        {
            SetSpot(target);
            route = new WalkRoute(FindWay(transform.position, spotPosition));
            body.SetVisible(true);
            body.Walk(gait, pace);
        }

        private void SetSpot(SettlerSpot target)
        {
            spot = target;
            spotPosition = target.transform.position;
        }

        private void Update()
        {
            if (route != null)
                Walk();
            else if (spot != null)
                SettlerBody.Turn(transform, spot.transform.forward);
        }

        private void Walk()
        {
            route.Advance(SettlerGaits.Speed(gait) * pace * transform.localScale.x * Time.deltaTime);
            transform.position = route.Position;
            if (route.Arrived)
                Arrive(SettlerBody.BlendSeconds);
            else
                SettlerBody.Turn(transform, route.Direction);
        }

        private void Arrive(float blendSeconds)
        {
            route = null;
            transform.position = spotPosition;
            if (blendSeconds <= 0)
                transform.rotation = spot.transform.rotation;
            body.SetVisible(!spot.LeavesSettlement);
            if (!spot.LeavesSettlement)
                body.Pose(spot.Pose, blendSeconds);
        }

        // Droga po siatce nawigacji; gdy jej nie ma, prosto do celu.
        private static List<Vector3> FindWay(Vector3 from, Vector3 to)
        {
            var points = new List<Vector3> { from };
            var path = new NavMeshPath();
            if (NavMesh.SamplePosition(from, out NavMeshHit start, NavSearchRadius, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out NavMeshHit end, NavSearchRadius, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete)
                points.AddRange(path.corners);
            points.Add(to);
            return points;
        }
    }
}
