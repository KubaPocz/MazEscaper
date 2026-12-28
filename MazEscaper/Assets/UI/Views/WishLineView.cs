using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz Dziennika z pragnieniem jednej osoby. Zmienia: tylko własne UI. Używane przez: JournalView.
    /// </summary>
    public class WishLineView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text wishText;
        [SerializeField] private TMP_Text progressText;

        public void Show(WishLine line)
        {
            portrait.Show(line.Portrait);
            nameText.text = line.Name;
            wishText.text = line.Wish;
            progressText.text = line.Progress;
        }
    }
}
