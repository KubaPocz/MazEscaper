using System;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: lista osadników z boku widoku osady, jeden pod drugim.
    /// Wejście: stan gry (Render, wołany przez GameController). Zmienia: tylko własne UI; chęci gracza przekazuje zdarzeniami.
    /// Używane przez: GameController, CenterTabsView (widoczność razem z zakładką Osada).
    /// </summary>
    public class SettlerListView : GameView
    {
        [SerializeField] private SettlerRowView rowPrefab;
        [SerializeField] private RectTransform container;

        private ViewPool<SettlerRowView> rows;

        public event Action<int> PersonClicked;
        public event Action<int, int> TakeBackRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;

        public override void Render(GameState state)
        {
            rows ??= new ViewPool<SettlerRowView>(rowPrefab, container, OnRowCreated);
            rows.Show(SettlerRowBuilder.Build(state), (view, row) => view.Show(row));
        }

        private void OnRowCreated(SettlerRowView row)
        {
            row.PersonClicked += id => PersonClicked?.Invoke(id);
            row.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die);
            row.RerollRequested += (id, die) => RerollRequested?.Invoke(id, die);
            row.RationToggled += id => RationToggled?.Invoke(id);
        }
    }
}
