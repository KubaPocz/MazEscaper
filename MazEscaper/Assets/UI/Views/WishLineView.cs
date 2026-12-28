using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz Dziennika z pragnieniem jednej osoby. Zmienia: tylko własne UI. Używane przez: JournalView.
    /// </summary>
    public class WishLineView : MonoBehaviour
    {
        [SerializeField] private TMP_Text initialText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text wishText;
        [SerializeField] private TMP_Text progressText;

        public void Show(WishLine line)
        {
            initialText.text = line.Name.Substring(0, 1);
            nameText.text = line.Name;
            wishText.text = line.Wish;
            progressText.text = line.Progress;
        }
    }
}
