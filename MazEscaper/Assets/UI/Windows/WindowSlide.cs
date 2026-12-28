using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: panel wysuwa się zza krawędzi ekranu przy każdym otwarciu okna. Siedzi na panelu wewnątrz nakładki okna,
    /// więc wystarczy mu włączenie obiektu. Zmienia: tylko położenie panelu.
    /// </summary>
    public class WindowSlide : MonoBehaviour
    {
        [Tooltip("Skąd przyjeżdża, liczone od miejsca docelowego.")]
        [SerializeField] private Vector2 offset = new Vector2(700, 0);
        [SerializeField] private float seconds = 0.2f;

        private RectTransform panel;
        private Vector2 target;
        private float elapsed;

        private void Awake()
        {
            panel = (RectTransform)transform;
            target = panel.anchoredPosition;
        }

        private void OnEnable()
        {
            elapsed = 0f;
            Place();
        }

        private void Update()
        {
            if (elapsed >= seconds)
                return;
            elapsed += Time.unscaledDeltaTime;
            Place();
        }

        // Na końcu zwalnia.
        private void Place()
        {
            float left = 1f - Mathf.Clamp01(elapsed / seconds);
            panel.anchoredPosition = target + offset * (left * left * left);
        }
    }
}
