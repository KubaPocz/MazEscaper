using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: drobny zwierzak, który biega między podanymi punktami, przystaje i rusza dalej.
    /// Zmienia: tylko własne położenie. Używane w: szczury w osadzie.
    /// </summary>
    public class Scurry : MonoBehaviour
    {
        private const float TurnSharpness = 9;

        [SerializeField] private Transform[] points;
        [SerializeField] private float speed = 5;
        [SerializeField] private float maxPause = 1.6f;
        [Tooltip("Rozrzut wokół punktu, żeby całe stado nie wchodziło w jedno miejsce.")]
        [SerializeField] private float spread = 1.8f;

        private Vector3 goal;
        private float pause;

        private void OnEnable()
        {
            ChooseGoal();
        }

        private void Update()
        {
            pause -= Time.deltaTime;
            if (pause > 0)
                return;
            Vector3 way = goal - transform.position;
            float step = speed * Time.deltaTime;
            if (way.magnitude <= step)
            {
                pause = Random.Range(0, maxPause);
                ChooseGoal();
                return;
            }
            transform.position += way.normalized * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-TurnSharpness * Time.deltaTime));
        }

        private void ChooseGoal()
        {
            Vector2 aside = Random.insideUnitCircle * spread;
            goal = points[Random.Range(0, points.Length)].position + new Vector3(aside.x, 0, aside.y);
        }
    }
}
