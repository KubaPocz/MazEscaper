using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: lista osadników z boku widoku osady, jeden pod drugim.
    /// Wejście: stan gry (Render, wołany przez GameController). Zmienia: tylko własne UI; chęci gracza przekazuje zdarzeniami.
    /// Używane przez: GameController.
    /// </summary>
    public class SettlerListView : GameView
    {
        [SerializeField] private SettlerRowView rowPrefab;
        [SerializeField] private RectTransform container;

        private readonly List<SettlerRowView> views = new List<SettlerRowView>();
        private ViewPool<SettlerRowView> rows;
        private int? selected;

        public event Action<int> PersonClicked;
        public event Action<int, int> TakeBackRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;

        public override void Render(GameState state)
        {
            rows ??= new ViewPool<SettlerRowView>(rowPrefab, container, OnRowCreated);
            rows.Show(SettlerRowBuilder.Build(state), (view, row) => view.Show(row));
            Select(selected);
        }

        // Osoba, której karta jest otwarta; null: żadna.
        public void Select(int? residentId)
        {
            selected = residentId;
            foreach (SettlerRowView view in views)
                view.SetSelected(view.ResidentId == residentId);
        }

        private void OnRowCreated(SettlerRowView row)
        {
            views.Add(row);
            row.PersonClicked += id => PersonClicked?.Invoke(id);
            row.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die);
            row.RerollRequested += (id, die) => RerollRequested?.Invoke(id, die);
            row.RationToggled += id => RationToggled?.Invoke(id);
        }
    }
}
