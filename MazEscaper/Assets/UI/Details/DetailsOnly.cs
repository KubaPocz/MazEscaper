using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje wskazane obiekty tylko razem ze szczegółami (DetailsMode), bez pisania kodu w widoku.
    /// Stoi na obiekcie, który jest zawsze włączony, np. na rodzicu tych obiektów.
    /// Zmienia: tylko widoczność wskazanych obiektów.
    /// </summary>
    public class DetailsOnly : MonoBehaviour
    {
        [SerializeField] private GameObject[] targets;

        private void OnEnable()
        {
            DetailsMode.Changed += Apply;
            Apply(DetailsMode.Shown);
        }

        private void OnDisable()
        {
            DetailsMode.Changed -= Apply;
        }

        private void Apply(bool shown)
        {
            foreach (GameObject target in targets)
                target.SetActive(shown);
        }
    }
}
