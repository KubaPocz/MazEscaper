using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: jedna osoba z ekipy w labiryncie: dochodzi na swoje miejsce i tam staje. Tylko pokazuje: gra na nią nie czeka.
    /// Zmienia: tylko własny model. Używane przez: ExpeditionCrewView.
    /// </summary>
    public class CrewFigure : MonoBehaviour
    {
        private SettlerBody body;
        private WalkRoute route;
        private float speed;
        private Vector3 facing;
        private SettlerPose pose;

        public void Setup(GameObject modelPrefab, RuntimeAnimatorController controller)
        {
            body = new SettlerBody(transform, modelPrefab, controller, new SettlerTool[0]);
        }

        public void PlaceAt(Vector3 position, Vector3 direction, SettlerPose newPose)
        {
            route = null;
            facing = direction;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            body.Pose(newPose, 0);
        }

        // path: od pierwszego do ostatniego punktu; po dojściu postać obraca się w podaną stronę.
        public void WalkIn(IReadOnlyList<Vector3> path, SettlerGait gait, float pace, Vector3 direction, SettlerPose newPose)
        {
            route = new WalkRoute(path);
            speed = SettlerGaits.Speed(gait) * pace * transform.localScale.x;
            facing = direction;
            pose = newPose;
            transform.SetPositionAndRotation(path[0], Quaternion.LookRotation(path[1] - path[0]));
            body.Walk(gait, pace);
        }

        private void Update()
        {
            if (route == null)
            {
                SettlerBody.Turn(transform, facing);
                return;
            }
            route.Advance(speed * Time.deltaTime);
            transform.position = route.Position;
            SettlerBody.Turn(transform, route.Direction);
            if (!route.Arrived)
                return;
            route = null;
            body.Pose(pose, SettlerBody.BlendSeconds);
        }
    }
}
