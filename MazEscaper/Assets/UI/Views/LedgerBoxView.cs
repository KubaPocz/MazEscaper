using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ramka jednego surowca w raporcie wieczornym: zapas przed i po oraz każdy przychód i ubytek w osobnej linii.
    /// Zmienia: tylko własne UI. Używane przez: EveningReportView.
    /// </summary>
    public class LedgerBoxView : MonoBehaviour
    {
        [SerializeField] private ResourceType resource;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text balance;
        [SerializeField] private TMP_Text names;
        [SerializeField] private TMP_Text amounts;
        [SerializeField] private TMP_Text note;

        public void Render(GameState state)
        {
            icon.sprite = UiItemIcons.Get(ResourceEntry.Icon(resource));
            icon.color = UiIconPalette.ResourceTint(resource);
            title.text = UiText.ResourceName(resource);
            balance.text = UiEveningReportText.LedgerBalance(state.EveningLedger, resource);
            var nameLines = new List<string>();
            var amountLines = new List<string>();
            foreach (LedgerEntry entry in state.EveningLedger.EntriesOf(resource))
            {
                nameLines.Add(UiEveningReportText.EntryName(state, entry));
                amountLines.Add(UiEveningReportText.EntryAmount(entry));
            }
            names.text = nameLines.Count > 0 ? string.Join("\n", nameLines) : UiText.Colored(UiColors.MutedHex, "bez zmian");
            amounts.text = string.Join("\n", amountLines);
            note.text = UiEveningReportText.LedgerNote(state, resource);
            note.gameObject.SetActive(note.text.Length > 0);
        }
    }
}
