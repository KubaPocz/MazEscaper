using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno kartki poprzedniej osady (GDD 8.2). Nowa kartka otwiera je sama wieczorem, nad raportem; starą otwiera Dziennik (Open).
    /// Zmienia: tylko własne UI; przeczytanie nowej zgłasza Read, otwarcie mapy MapRequested. Treść układa JournalBuilder.
    /// </summary>
    public class DiaryPageView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text zoneText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text captionText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text clueTitle;
        [SerializeField] private TMP_Text clueNote;
        [SerializeField] private RectTransform slotsContainer;
        [SerializeField] private PageSlotView slotPrefab;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text footNote;
        [SerializeField] private Button mapButton;
        [SerializeField] private Button takeButton;
        [SerializeField] private TMP_Text takeLabel;

        public event Action<Landmark> Read;
        public event Action<int?> MapRequested;

        private ViewPool<PageSlotView> slots;
        private GameState state;
        private Landmark shown;
        private DiaryPageDetails details;

        private void Awake()
        {
            slots = new ViewPool<PageSlotView>(slotPrefab, slotsContainer);
            takeButton.onClick.AddListener(Finish);
            mapButton.onClick.AddListener(OnMapClicked);
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            FoundPage unread = state.IsOver ? null : state.Pages.Find(page => !page.IsRead);
            if (unread != null)
                Open(unread.Landmark);
            else if (state.IsOver)
                window.Close();
        }

        public void Open(Landmark landmark)
        {
            shown = landmark;
            details = JournalBuilder.Page(state, landmark);
            zoneText.text = details.Zone;
            titleText.text = details.Title;
            captionText.text = details.Caption;
            bodyText.text = details.Text;
            clueTitle.text = details.ClueTitle;
            clueNote.text = details.ClueNote;
            slots.Show(details.Collection, (view, found) => view.Show(found));
            countText.text = details.CountText;
            footNote.gameObject.SetActive(details.IsNew);
            takeLabel.text = details.IsNew ? "Zabierz kartkę" : "Zamknij";
            window.Open();
        }

        // Najpierw zamyka: zgłoszenie odświeża widoki i może od razu otworzyć następną nową kartkę.
        private void Finish()
        {
            window.Close();
            if (details.IsNew)
                Read?.Invoke(shown);
        }

        private void OnMapClicked()
        {
            int sectorId = details.SectorId;
            Finish();
            MapRequested?.Invoke(sectorId);
        }
    }
}
