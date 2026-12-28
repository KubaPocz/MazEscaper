using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: treść okna raportu wieczornego: cztery surowce, wyprawa (gdy wróciła), ludzie i jutro.
    /// Wejście: księga i zmiany z ostatniego wieczoru (przed pierwszym wieczorem okno jest puste). Teksty: UiEveningReportText.
    /// Zmienia: tylko własne UI. Używane przez: GameController (lista widoków).
    /// </summary>
    public class EveningReportView : GameView
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject content;
        [SerializeField] private LedgerBoxView[] ledgers;
        [SerializeField] private GameObject expeditionBox;
        [SerializeField] private TMP_Text expeditionText;
        [SerializeField] private RectTransform peopleContainer;
        [SerializeField] private RectTransform tomorrowContainer;
        [SerializeField] private DetailRowView rowPrefab;

        private ViewPool<DetailRowView> people;
        private ViewPool<DetailRowView> tomorrow;

        // Raport opisuje wieczór, więc rano i w dzień zostaje bez zmian (statusy i stres już należą do nowego dnia).
        private bool shown;

        public override void Render(GameState state)
        {
            bool ready = state.EveningReport != null && state.EveningLedger != null;
            content.SetActive(ready);
            if (!ready)
            {
                title.text = "Raport po pierwszym wieczorze";
                shown = false;
                return;
            }
            if (shown && state.Phase != Phase.Evening)
                return;
            shown = true;
            int day = state.Phase == Phase.Evening ? state.CurrentDay : state.CurrentDay - 1;
            title.text = $"Wieczor, dzien {day}";
            foreach (LedgerBoxView ledger in ledgers)
                ledger.Render(state);
            string expeditions = UiEveningReportText.Expeditions(state);
            expeditionBox.SetActive(expeditions.Length > 0);
            expeditionText.text = expeditions;
            people ??= new ViewPool<DetailRowView>(rowPrefab, peopleContainer);
            tomorrow ??= new ViewPool<DetailRowView>(rowPrefab, tomorrowContainer);
            people.Show(UiEveningReportText.People(state), (view, row) => view.Show(row));
            tomorrow.Show(UiEveningReportText.Tomorrow(state), (view, row) => view.Show(row));
        }
    }
}
