using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: kłódka przy przejściu, które zaraz się zamknie; z Shiftem mówi, kiedy.
    /// Zmienia: tylko własne UI. Używane przez: World.LabyrinthPinsView.
    /// </summary>
    public class ClosingPinView : MonoBehaviour
    {
        [SerializeField] private TMP_Text time;
        [SerializeField] private TooltipTrigger tooltip;

        public void Show(string timeText)
        {
            gameObject.SetActive(true);
            time.text = timeText;
            tooltip.Text = $"To przejscie zamknie sie {timeText}.";
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
