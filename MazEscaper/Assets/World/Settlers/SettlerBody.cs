using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: ciało postaci: model, animacja i narzędzie w dłoni. O tym, gdzie i dokąd idzie, decyduje właściciel.
    /// Zmienia: tylko własny model. Używane przez: SettlerFigure (osada), CrewFigure (labirynt).
    /// </summary>
    public class SettlerBody
    {
        public const float BlendSeconds = 0.25f;
        private const float TurnSharpness = 10;

        private readonly Dictionary<SettlerPose, GameObject> tools = new Dictionary<SettlerPose, GameObject>();
        private readonly GameObject model;
        private readonly Animator animator;
        private readonly Transform head;

        public Vector3 HeadPosition => head.position;

        public SettlerBody(Transform parent, GameObject modelPrefab, RuntimeAnimatorController controller, IReadOnlyList<SettlerTool> toolPrefabs)
        {
            model = Object.Instantiate(modelPrefab, parent);
            animator = model.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            foreach (SettlerTool tool in toolPrefabs)
            {
                GameObject held = Object.Instantiate(tool.Prefab, hand);
                held.SetActive(false);
                tools[tool.Pose] = held;
            }
        }

        public void SetVisible(bool visible)
        {
            model.SetActive(visible);
        }

        public void Pose(SettlerPose pose, float blendSeconds)
        {
            animator.speed = 1;
            // Losowy moment ruchu: inaczej wszyscy kopaliby równo.
            animator.CrossFadeInFixedTime(pose.ToString(), blendSeconds, 0, Random.value * animator.GetCurrentAnimatorStateInfo(0).length);
            ShowTool(pose);
        }

        // pace: ile razy szybciej od zwykłego spaceru; animacja przyspiesza tak samo, więc stopy się nie ślizgają.
        public void Walk(SettlerGait gait, float pace)
        {
            ShowTool(null);
            animator.speed = pace;
            animator.CrossFadeInFixedTime(gait.ToString(), BlendSeconds * pace);
        }

        // Płynny obrót postaci w stronę marszu albo pracy.
        public static void Turn(Transform figure, Vector3 direction)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            float part = 1 - Mathf.Exp(-TurnSharpness * Time.deltaTime);
            figure.rotation = Quaternion.Slerp(figure.rotation, Quaternion.LookRotation(direction), part);
        }

        private void ShowTool(SettlerPose? pose)
        {
            foreach ((SettlerPose toolPose, GameObject tool) in tools)
                tool.SetActive(toolPose == pose);
        }
    }
}
