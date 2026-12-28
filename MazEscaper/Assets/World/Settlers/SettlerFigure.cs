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
        private const float BlendSeconds = 0.25f;
        private const float TurnSharpness = 10;
        // Jak daleko od punktu szukać miejsca, po którym da się chodzić (ławka albo wnętrze budynku leżą poza siatką).
        private const float NavSearchRadius = 4;

        private readonly Dictionary<SettlerPose, GameObject> tools = new Dictionary<SettlerPose, GameObject>();
        private GameObject model;
        private Animator animator;
        private float pace;
        private SettlerSpot spot;
        private Vector3 spotPosition;
        private WalkRoute route;
        private SettlerGait gait;

        // walkPace: ile razy szybciej od zwykłego spaceru; animacja przyspiesza tak samo, więc stopy się nie ślizgają.
        public void Setup(GameObject modelPrefab, RuntimeAnimatorController controller, IReadOnlyList<SettlerTool> toolPrefabs, float walkPace)
        {
            pace = walkPace;
            model = Instantiate(modelPrefab, transform);
            animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (SettlerTool tool in toolPrefabs)
            {
                GameObject held = Instantiate(tool.Prefab, hand);
                held.SetActive(false);
                tools[tool.Pose] = held;
            }
        }

        // Od razu na miejscu: początek gry i wczytany zapis.
        public void PlaceAt(SettlerSpot target)
        {
            SetSpot(target);
            Arrive(0);
        }

        public void GoTo(SettlerSpot target, SettlerGait newGait)
        {
            bool gaitChanged = gait != newGait;
            gait = newGait;
            // Punkt przy placu budowy przesuwa się razem z nim.
            if (target != spot || target.transform.position != spotPosition)
                StartWalk(target);
            else if (route != null && gaitChanged)
                PlayWalk();
        }

        private void StartWalk(SettlerSpot target)
        {
            SetSpot(target);
            route = new WalkRoute(FindWay(transform.position, spotPosition));
            model.SetActive(true);
            ShowTool(null);
            PlayWalk();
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
                Turn(spot.transform.forward);
        }

        private void Walk()
        {
            route.Advance(SettlerGaits.Speed(gait) * pace * transform.localScale.x * Time.deltaTime);
            transform.position = route.Position;
            if (route.Arrived)
                Arrive(BlendSeconds);
            else
                Turn(route.Direction);
        }

        private void Arrive(float blendSeconds)
        {
            route = null;
            transform.position = spotPosition;
            if (blendSeconds <= 0)
                transform.rotation = spot.transform.rotation;
            model.SetActive(!spot.LeavesSettlement);
            if (spot.LeavesSettlement)
                return;
            animator.speed = 1;
            // Losowy moment ruchu: inaczej wszyscy kopaliby równo.
            animator.CrossFadeInFixedTime(spot.Pose.ToString(), blendSeconds, 0, Random.value * animator.GetCurrentAnimatorStateInfo(0).length);
            ShowTool(spot.Pose);
        }

        private void PlayWalk()
        {
            animator.speed = pace;
            animator.CrossFadeInFixedTime(gait.ToString(), BlendSeconds * pace);
        }

        private void ShowTool(SettlerPose? pose)
        {
            foreach ((SettlerPose toolPose, GameObject tool) in tools)
                tool.SetActive(toolPose == pose);
        }

        private void Turn(Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            float part = 1 - Mathf.Exp(-TurnSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), part);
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
