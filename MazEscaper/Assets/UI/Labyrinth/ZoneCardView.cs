using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta strefy klikniętej na makiecie labiryntu albo na mapie 2D: czym jest, ile trwa droga i przycisk do planu wyprawy.
    /// Zmienia: tylko własne UI i wspólny wybór (zamknięcie karty). Używane przez: GameController.
    /// </summary>
    public class ZoneCardView : GameView
    {
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private ExpeditionDraft draft;
        [SerializeField] private GameObject card;
        [Tooltip("Czy w tym samym miejscu staja panele planu i wyprawy w toku, wiec karta im ustepuje.")]
        [SerializeField] private bool yieldsToExpedition = true;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private InfoRowView rowPrefab;
        [SerializeField] private TMP_Text reason;
        [SerializeField] private Button planButton;
        [SerializeField] private TMP_Text planLabel;
        [SerializeField] private Button closeButton;

        private GameState state;
        private ViewPool<InfoRowView> rows;

        public event Action PlanRequested;

        private void Awake()
        {
            closeButton.onClick.AddListener(() => selection.Select(null));
            planButton.onClick.AddListener(() => PlanRequested?.Invoke());
        }

        // Panel jest włączony tylko nad labiryntem, a wybór może się zmienić, gdy jest ukryty.
        private void OnEnable()
        {
            selection.Changed += Refresh;
            draft.Changed += Refresh;
            if (state != null)
                Refresh();
        }

        private void OnDisable()
        {
            selection.Changed -= Refresh;
            draft.Changed -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void Refresh()
        {
            Sector sector = selection.SectorId.HasValue ? state.Labyrinth.Get(selection.SectorId.Value) : null;
            // Plan i wyprawa w toku mają własne panele.
            Expedition active = ExpeditionRules.FindActive(state);
            bool taken = yieldsToExpedition && (draft.IsOpen || (active != null && active.Target == sector?.Id));
            bool shown = sector != null && !taken;
            card.SetActive(shown);
            if (!shown)
                return;
            title.text = UiExpeditionPlanText.Title(state, sector);
            subtitle.text = UiExpeditionPlanText.Subtitle(state, sector);
            List<(string caption, string value)> values = UiZoneCard.Rows(state, sector);
            rows ??= new ViewPool<InfoRowView>(rowPrefab, rowsContainer);
            rows.Show(values, (view, row) => view.Show(row.caption, row.value));
            string blocked = UiZoneCard.Reason(state, sector);
            reason.gameObject.SetActive(blocked.Length > 0);
            reason.text = blocked;
            string label = UiZoneCard.ButtonLabel(state, sector);
            planButton.gameObject.SetActive(label.Length > 0);
            planLabel.text = label;
        }
    }
}
