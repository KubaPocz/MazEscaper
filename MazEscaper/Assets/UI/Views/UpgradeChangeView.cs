using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>Rola: wiersz "co się zmieni": nazwa, teraz i po budowie. Używane przez: SettlementUpgradesView.</summary>
    public class UpgradeChangeView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text before;
        [SerializeField] private TMP_Text after;

        public void Show(UpgradeChange change)
        {
            nameText.text = change.Name;
            before.text = change.Before;
            after.text = UiText.Bonus($"<b>{change.After}</b>");
        }
    }
}
