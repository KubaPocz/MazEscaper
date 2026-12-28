using System;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: część listy okna Warsztatu pod jednym nagłówkiem ("Mozesz zrobic teraz"). Zmienia: tylko własne UI. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopSectionView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private RectTransform container;
        [SerializeField] private WorkshopRowView rowPrefab;

        private ViewPool<WorkshopRowView> rows;

        public event Action<WorkshopEntry> Clicked;

        public void Show(WorkshopSection section)
        {
            rows = rows ?? new ViewPool<WorkshopRowView>(rowPrefab, container, row => row.Clicked += entry => Clicked?.Invoke(entry));
            title.text = section.Title;
            rows.Show(section.Rows, (view, row) => view.Show(row));
        }
    }
}
