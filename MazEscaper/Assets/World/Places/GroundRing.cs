using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: krąg na ziemi wokół budynku, na który gracz może upuścić trzymaną kość.
    /// Zmienia: tylko własną linię. Używane przez: SettlementPlacesView.
    /// </summary>
    // Obiekt jest obrócony tak, że jego płaszczyzna XY leży na ziemi.
    [RequireComponent(typeof(LineRenderer))]
    public class GroundRing : MonoBehaviour
    {
        private const int Points = 64;

        [SerializeField] private LineRenderer line;
        // Nad ziemią, żeby nie zasłaniała go trawa ani nierówność terenu.
        [SerializeField] private float height = 0.4f;

        public void Show(Vector3 center, float radius)
        {
            transform.position = new Vector3(center.x, height, center.z);
            line.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float angle = i * Mathf.PI * 2 / Points;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius);
            }
            line.enabled = true;
        }

        public void Hide()
        {
            line.enabled = false;
        }
    }
}
