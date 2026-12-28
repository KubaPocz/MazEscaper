using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wiersz listy w oknie Warsztatu: ikona, nazwa, do czego służy, małe ikony części albo kreski użyć i stan z prawej.
    /// Zmienia: tylko własne UI. Kliknięcie zgłasza zdarzeniem. Używane przez: WorkshopSectionView.
    /// </summary>
    public class WorkshopRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private TMP_Text statusText;
        [Tooltip("Małe ikony części z przepisu, po kolei.")]
        [SerializeField] private Image[] partIcons;
        [SerializeField] private ProgressPipsView uses;

        private WorkshopEntry entry;

        public event Action<WorkshopEntry> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(entry));
        }

        public void Show(WorkshopRow row)
        {
            entry = row.Entry;
            icon.sprite = UiItemIcons.Get(row.IconId);
            nameText.text = row.Name;
            noteText.text = row.Note;
            statusText.text = row.Status;
            border.color = row.Selected ? UiColors.ToggleOn : UiColors.ToggleOff;
            fill.color = row.Selected ? UiColors.SelectedFill : UiColors.Row;
            for (int i = 0; i < partIcons.Length; i++)
            {
                partIcons[i].gameObject.SetActive(i < row.Parts.Count);
                if (i >= row.Parts.Count)
                    continue;
                partIcons[i].sprite = UiItemIcons.Get(row.Parts[i].partId);
                partIcons[i].color = row.Parts[i].owned ? UiColors.Text : UiColors.IconDimmed;
            }
            if (row.MaxUses > 0)
                uses.Show(row.Uses, row.MaxUses, UiColors.Good);
            else
                uses.Hide();
        }
    }
}
