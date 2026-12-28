using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: linia "co wiadomo" i skąd to wiadomo. Zmienia: tylko własne UI. Używane przez: GoalCardView.
    /// </summary>
    public class ClueLineView : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private TMP_Text source;

        public void Show(string clue, string from)
        {
            text.text = clue;
            source.text = from;
        }
    }
}
