using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta celu w Dzienniku: wskazówki, pasujące strefy i przycisk do mapy.
    /// Zmienia: tylko własne UI; kliknięcie zgłasza MapClicked. Używane przez: JournalView.
    /// </summary>
    public class GoalCardView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text count;
        [SerializeField] private RectTransform linesContainer;
        [SerializeField] private ClueLineView linePrefab;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private Button mapButton;

        /// <summary>Strefa celu, gdy jest już znana; null = pokaż całą mapę.</summary>
        public event Action<int?> MapClicked;

        private ViewPool<ClueLineView> lines;
        private int? sectorId;

        private void Awake()
        {
            mapButton.onClick.AddListener(() => MapClicked?.Invoke(sectorId));
        }

        public void Show(GoalCard card)
        {
            lines ??= new ViewPool<ClueLineView>(linePrefab, linesContainer);
            sectorId = card.SectorId;
            icon.sprite = UiItemIcons.Get(card.IconId);
            title.text = card.Title;
            count.text = UiText.Bonus(card.Count);
            lines.Show(card.Lines, (view, line) => view.Show(line.Text, line.Source));
            summary.text = card.Summary;
        }
    }
}
