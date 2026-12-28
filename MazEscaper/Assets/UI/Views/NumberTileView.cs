using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: duża liczba z podpisem. Zmienia: tylko własne UI. Używane przez: EndingView.
    /// </summary>
    public class NumberTileView : MonoBehaviour
    {
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private TMP_Text captionText;

        public void Show(string value, string caption)
        {
            valueText.text = value;
            captionText.text = caption;
        }
    }
}
