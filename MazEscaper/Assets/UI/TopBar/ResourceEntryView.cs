using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: jeden surowiec na górnym pasku: ikona, ilość i pod nią "jutro N". Używane przez: ResourceBoxView.</summary>
    public class ResourceEntryView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text amount;
        [SerializeField] private TMP_Text tomorrow;

        public void Show(ResourceEntry entry)
        {
            icon.sprite = UiItemIcons.Get(entry.IconId);
            icon.color = UiIconPalette.ResourceTint(entry.Resource);
            amount.text = entry.Amount;
            tomorrow.gameObject.SetActive(entry.Tomorrow.HasValue);
            tomorrow.text = $"jutro {entry.Tomorrow}";
        }
    }
}
