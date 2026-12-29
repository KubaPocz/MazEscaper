using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>Rola: podpis na stole warsztatu: taśma pod częścią albo napis kredą. Zmienia: tylko własne UI. Używane przez: WorkshopTableView.</summary>
    public class TableLabelView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;

        public void Show(string label, bool bright, Vector2 screenPoint, float strength)
        {
            text.text = label;
            group.alpha = strength * (bright ? 1 : 0.5f);
            transform.position = screenPoint;
        }
    }
}
