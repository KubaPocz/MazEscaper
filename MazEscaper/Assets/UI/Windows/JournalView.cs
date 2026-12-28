using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: Dziennik (GDD 10.1): co wiadomo o Komorze i Wyjściu, pragnienia osadników i kartki poprzedniej osady; na drugiej zakładce
    /// wszystkie zdarzenia dzień po dniu (EventLogView). Otwiera się w każdej fazie.
    /// Zmienia: tylko własne UI; otwarcie mapy i kartki zgłasza zdarzeniami. Treść układa JournalBuilder.
    /// </summary>
    public class JournalView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private Button notesTab;
        [SerializeField] private Button logTab;
        [SerializeField] private GameObject notesPage;
        [SerializeField] private GameObject logPage;
        [SerializeField] private RectTransform goalsContainer;
        [SerializeField] private GoalCardView goalPrefab;
        [SerializeField] private GameObject wishesCard;
        [SerializeField] private RectTransform wishesContainer;
        [SerializeField] private WishLineView wishPrefab;
        [SerializeField] private TMP_Text pagesCaption;
        [SerializeField] private RectTransform pagesContainer;
        [SerializeField] private PageTileView pagePrefab;

        public event Action<int?> MapRequested;
        public event Action<Landmark> PageRequested;

        private ViewPool<GoalCardView> goals;
        private ViewPool<WishLineView> wishes;
        private ViewPool<PageTileView> pages;
        private GameState state;

        private void Awake()
        {
            goals = new ViewPool<GoalCardView>(goalPrefab, goalsContainer, card => card.MapClicked += OnMapClicked);
            wishes = new ViewPool<WishLineView>(wishPrefab, wishesContainer);
            pages = new ViewPool<PageTileView>(pagePrefab, pagesContainer, tile => tile.Clicked += landmark => PageRequested?.Invoke(landmark));
            notesTab.onClick.AddListener(() => ShowTab(false));
            logTab.onClick.AddListener(() => ShowTab(true));
            window.Opened += Refresh;
            ShowTab(false);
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
            goals.Show(JournalBuilder.Goals(state), (view, card) => view.Show(card));
            List<WishLine> lines = JournalBuilder.Wishes(state);
            wishesCard.SetActive(lines.Count > 0);
            wishes.Show(lines, (view, line) => view.Show(line));
            pagesCaption.text = JournalBuilder.PagesCaption(state);
            pages.Show(JournalBuilder.Pages(state), (view, entry) => view.Show(entry));
        }

        private void ShowTab(bool log)
        {
            notesPage.SetActive(!log);
            logPage.SetActive(log);
            notesTab.targetGraphic.color = log ? UiColors.ToggleOff : UiColors.ToggleOn;
            logTab.targetGraphic.color = log ? UiColors.ToggleOn : UiColors.ToggleOff;
        }

        private void OnMapClicked(int? sectorId)
        {
            window.Close();
            MapRequested?.Invoke(sectorId);
        }
    }
}
