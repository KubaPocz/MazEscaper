using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: pasek stresu z kreskami progów (gorsze kości, Strach). Zmienia: tylko własne UI. Używane przez: SettlerRowView.
    /// </summary>
    public class StressBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform[] marks;

        // Wartości od 0 do 1.
        public void Show(float value, float[] thresholds)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].gameObject.SetActive(i < thresholds.Length);
                if (i < thresholds.Length)
                    marks[i].anchorMin = marks[i].anchorMax = new Vector2(thresholds[i], 0.5f);
            }
        }
    }
}
