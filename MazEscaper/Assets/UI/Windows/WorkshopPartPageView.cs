using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: strona jednej części w oknie Warsztatu: co to jest, z jakich przepisów powstanie coś z niej i co ulepszy.
    /// Zmienia: tylko własne UI. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopPartPageView : MonoBehaviour
    {
        // Lista ulepszanych przedmiotów dłuższa niż ta przechodzi do drugiej kolumny.
        private const int ColumnRows = 6;

        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text stock;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private RectTransform makesContainer;
        [SerializeField] private RectTransform upgradesContainer;
        [SerializeField] private GameObject moreColumn;
        [SerializeField] private RectTransform moreContainer;
        [SerializeField] private IconLineView linePrefab;

        private ViewPool<IconLineView> makes;
        private ViewPool<IconLineView> upgrades;
        private ViewPool<IconLineView> more;

        private void Awake()
        {
            makes = new ViewPool<IconLineView>(linePrefab, makesContainer);
            upgrades = new ViewPool<IconLineView>(linePrefab, upgradesContainer);
            more = new ViewPool<IconLineView>(linePrefab, moreContainer);
        }

        public void Show(PartPage page)
        {
            icon.sprite = UiItemIcons.Get(page.IconId);
            title.text = page.Title;
            description.text = page.Description;
            stock.text = page.Stock;
            effect.text = page.Effect;
            makes.Show(page.MakesTiles, (view, line) => view.Show(line));
            int split = Mathf.Min(ColumnRows, page.UpgradesTiles.Count);
            List<TileContent> rest = page.UpgradesTiles.GetRange(split, page.UpgradesTiles.Count - split);
            upgrades.Show(page.UpgradesTiles.GetRange(0, split), (view, line) => view.Show(line));
            moreColumn.SetActive(rest.Count > 0);
            more.Show(rest, (view, line) => view.Show(line));
        }
    }
}
