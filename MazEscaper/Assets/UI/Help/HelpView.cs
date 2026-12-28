using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: Pomoc wysuwana z prawej: poznane statusy z tym, jak je zdjąć, i zasady gry. Legenda kolorów jest częścią sceny.
    /// Zmienia: tylko własne UI. Treść układa HelpBuilder; co gracz zna, mówi StatusCodexView.
    /// </summary>
    public class HelpView : GameView
    {
        private const int StatusTab = 0;

        [SerializeField] private WindowView window;
        [SerializeField] private StatusCodexView codexView;
        [SerializeField] private TabStripView tabs;
        [SerializeField] private GameObject statusesPage;
        [SerializeField] private RectTransform statusesContainer;
        [SerializeField] private GameObject unknownRow;
        [SerializeField] private TMP_Text unknownText;
        [SerializeField] private GameObject rulesPage;
        [SerializeField] private RectTransform rulesContainer;
        [SerializeField] private DetailRowView rowPrefab;

        private ViewPool<DetailRowView> statuses;
        private ViewPool<DetailRowView> rules;
        private GameState state;

        private void Awake()
        {
            statuses = new ViewPool<DetailRowView>(rowPrefab, statusesContainer);
            rules = new ViewPool<DetailRowView>(rowPrefab, rulesContainer);
            tabs.Clicked += ShowTab;
            window.Opened += Refresh;
            ShowTab(StatusTab);
        }

        private void OnDestroy()
        {
            tabs.Clicked -= ShowTab;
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
            statuses.Show(HelpBuilder.Statuses(state, codexView.Codex), (view, row) => view.Show(row));
            string unknown = HelpBuilder.UnknownNote(state, codexView.Codex);
            unknownRow.SetActive(unknown.Length > 0);
            unknownText.text = unknown;
            rules.Show(HelpBuilder.Rules(state), (view, row) => view.Show(row));
        }

        private void ShowTab(int tab)
        {
            tabs.Select(tab);
            statusesPage.SetActive(tab == StatusTab);
            rulesPage.SetActive(tab != StatusTab);
        }
    }
}
