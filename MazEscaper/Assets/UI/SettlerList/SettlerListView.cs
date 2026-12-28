using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: lista osadników z boku ekranu, jeden pod drugim. Przy planowaniu wyprawy osoby przeciąga się stąd do ekipy.
    /// Wejście: stan gry (Render, wołany przez GameController). Zmienia: tylko własne UI; chęci gracza przekazuje zdarzeniami.
    /// Używane przez: GameController.
    /// </summary>
    public class SettlerListView : GameView
    {
        [SerializeField] private SettlerRowView rowPrefab;
        [SerializeField] private RectTransform container;
        [SerializeField] private ExpeditionDraft draft;

        private readonly List<SettlerRowView> views = new List<SettlerRowView>();
        private ViewPool<SettlerRowView> rows;
        private int? selected;
        private GameState state;

        public event Action<int> PersonClicked;
        public event Action<int, int> TakeBackRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;

        private void OnEnable()
        {
            draft.Changed += Refresh;
        }

        private void OnDisable()
        {
            draft.Changed -= Refresh;
        }

        /// <summary>Kości pierwszej osoby, która może jeszcze jakąś położyć; null, gdy nikt nie może.</summary>
        public Rect? FreeDiceArea
        {
            get
            {
                foreach (SettlerRowView view in views)
                {
                    if (view.gameObject.activeInHierarchy && view.FreeDiceArea is Rect area)
                        return area;
                }
                return null;
            }
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void Refresh()
        {
            rows ??= new ViewPool<SettlerRowView>(rowPrefab, container, OnRowCreated);
            rows.Show(SettlerRowBuilder.Build(state, draft), (view, row) => view.Show(row));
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
            row.PersonReturned += draft.Remove;
            row.PersonClicked += id => PersonClicked?.Invoke(id);
            row.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die);
            row.RerollRequested += (id, die) => RerollRequested?.Invoke(id, die);
            row.RationToggled += id => RationToggled?.Invoke(id);
        }
    }
}
