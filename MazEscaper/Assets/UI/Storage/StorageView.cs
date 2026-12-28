using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Magazyn: surowce, przedmioty na wyprawę, leki i części. Otwiera je kliknięcie surowców na górnym pasku.
    /// Zmienia: tylko własne UI; przejście do Warsztatu (z częścią albo bez) zgłasza zdarzeniem. Treść układa StorageBuilder.
    /// Używane przez: GameController.
    /// </summary>
    public class StorageView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private RectTransform stocksContainer;
        [SerializeField] private StockCardView stockPrefab;
        [SerializeField] private RectTransform itemsContainer;
        [SerializeField] private DetailRowView rowPrefab;
        [SerializeField] private GameObject noItemsText;
        [SerializeField] private DetailRowView medicineRow;
        [SerializeField] private TMP_Text partsTitle;
        [SerializeField] private RectTransform partsContainer;
        [SerializeField] private ChoiceTileView partPrefab;
        [SerializeField] private TMP_Text workshopNote;
        [SerializeField] private Button workshopButton;

        /// <summary>Część, której stronę pokazać; null: sam Warsztat.</summary>
        public event Action<string> WorkshopRequested;

        private ViewPool<StockCardView> stocks;
        private ViewPool<DetailRowView> items;
        private ViewPool<ChoiceTileView> parts;
        private GameState state;

        private void Awake()
        {
            stocks = new ViewPool<StockCardView>(stockPrefab, stocksContainer);
            items = new ViewPool<DetailRowView>(rowPrefab, itemsContainer);
            parts = new ViewPool<ChoiceTileView>(partPrefab, partsContainer, tile => tile.Clicked += id => WorkshopRequested?.Invoke(id));
            workshopButton.onClick.AddListener(() => WorkshopRequested?.Invoke(null));
            window.Opened += Refresh;
        }

        private void OnDestroy()
        {
            window.Opened -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        private void Refresh()
        {
            stocks.Show(StorageBuilder.Stocks(state), (view, card) => view.Show(card));
            List<DetailRow> rows = StorageBuilder.Items(state);
            items.Show(rows, (view, row) => view.Show(row));
            noItemsText.SetActive(rows.Count == 0);
            medicineRow.Show(StorageBuilder.Medicine(state));
            partsTitle.text = $"Czesci: {state.Parts.Total}";
            parts.Show(WorkshopRows.Parts(state, null), (view, tile) => view.Show(tile, true));
            workshopNote.text = StorageBuilder.WorkshopNote(state);
        }
    }
}
