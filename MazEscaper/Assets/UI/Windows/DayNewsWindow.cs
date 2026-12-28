using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: okienko "Co sie zmienilo": otwiera się samo raz dziennie, gdy od wieczoru stało się coś ważnego.
    /// Gdy ekipa czeka na decyzję, najpierw jest decyzja. Na początku wieczoru znika.
    /// Zmienia: tylko własne UI. Treść układa DayNews. Używane przez: GameController (lista widoków, za oknem decyzji).
    /// </summary>
    public class DayNewsWindow : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private DetailRowView rowPrefab;
        [SerializeField] private RectTransform container;

        private ViewPool<DetailRowView> rows;
        private int shownOnDay = -1;

        public override void Render(GameState state)
        {
            if (state.Phase != Phase.Day)
                window.Close();
            if (state.Phase != Phase.Day || shownOnDay == state.CurrentDay || ExpeditionEventRules.PendingDecision(state) != null)
                return;
            shownOnDay = state.CurrentDay;
            List<DetailRow> news = DayNews.Build(state);
            if (news.Count == 0)
                return;
            rows ??= new ViewPool<DetailRowView>(rowPrefab, container);
            rows.Show(news, (view, row) => view.Show(row));
            window.Open();
        }
    }
}
