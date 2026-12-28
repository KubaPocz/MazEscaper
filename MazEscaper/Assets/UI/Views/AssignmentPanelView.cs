using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran przydziału kości: tabela (stanowiska, dzień wolny, Warsztat) z wierszami osadników i panel "Dzis w osadzie" z kartami.
    /// Tabela ma stałe kolumny, a to, co zmienia się z dnia na dzień (wydarzenia, opieka, Ognisko, budowa), jest na kartach.
    /// Wejście: stan gry (Render, wołany przez GameController po każdej komendzie i zmianie fazy).
    /// Zmienia: tylko własne UI; kliknięcia i upuszczenia przekazuje zdarzeniami do kontrolera.
    /// Używane przez: GameController (lista widoków i zdarzenia).
    /// </summary>
    public class AssignmentPanelView : GameView
    {
        // Najmniejsza szerokość kolumny i odstęp, te same w nagłówkach i w wierszach, żeby kolumny się zgadzały; resztę miejsca dzielą po równo.
        private const float ColumnWidth = 96f;
        private const float ColumnSpacing = 8f;

        [SerializeField] private Transform rowContainer;
        [SerializeField] private AssignmentRowView assignmentRowPrefab;
        [SerializeField] private Transform labelContainer;
        [SerializeField] private StationHeaderView headerPrefab;
        [SerializeField] public Button undoButton;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private SettlementDayView dayView;

        private readonly List<AssignmentRowView> rows = new List<AssignmentRowView>();
        private readonly List<StationHeaderView> headers = new List<StationHeaderView>();
        private readonly List<string> columns = new List<string>();
        private GameState lastState;

        public event Action<int, string> AssignRequested;
        public event Action<int, int, string> DieMoveRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;
        public event Action<int> PersonClicked;
        /// <summary>Kliknięty nagłówek Warsztatu: gracz chce wybrać, co ma powstać.</summary>
        public event Action WorkshopRequested;

        private void Awake()
        {
            dayView.DieDropped += OnCardDieDropped;
        }

        private void OnDestroy()
        {
            dayView.DieDropped -= OnCardDieDropped;
        }

        public override void Render(GameState state)
        {
            lastState = state;
            EnsureColumns(state);
            EnsureRows(state);
            // Najpierw karty: wiersze układają na nich swoje kości.
            dayView.Render(state);
            foreach (AssignmentRowView row in rows)
                row.Refresh(state);
            UpdateHeaders(state);
            noteText.text = UiAssignmentText.Note(state);
        }

        private void EnsureColumns(GameState state)
        {
            if (columns.Count > 0)
                return;
            foreach (PositionDefinition position in state.Content.Positions)
                columns.Add(position.Id);
            columns.Add(AssignmentPlan.RestId);
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Workshop)
                    columns.Add(action.Id);
            }
            foreach (string unused in columns)
            {
                StationHeaderView header = Instantiate(headerPrefab, labelContainer);
                header.Clicked += OnWorkshopHeaderClicked;
                var layout = header.GetComponent<LayoutElement>();
                layout.preferredWidth = layout.minWidth = ColumnWidth;
                layout.flexibleWidth = 1f;
                headers.Add(header);
            }
        }

        // Wiersze powstają raz (albo od nowa, gdy zmieni się skład osady).
        private void EnsureRows(GameState state)
        {
            if (rows.Count == state.ResidentCount)
                return;
            foreach (AssignmentRowView row in rows)
                Destroy(row.gameObject);
            rows.Clear();
            foreach (Resident resident in state.Residents)
            {
                AssignmentRowView row = Instantiate(assignmentRowPrefab, rowContainer);
                row.AssignRequested += OnRowAssignRequested;
                row.DieMoveRequested += OnRowDieMoveRequested;
                row.RerollRequested += OnRowRerollRequested;
                row.RationToggled += OnRowRationToggled;
                row.PersonClicked += id => PersonClicked?.Invoke(id);
                row.DieDragStarted += OnRowDieDragStarted;
                row.DieDragEnded += OnRowDieDragEnded;
                row.Setup(resident, dayView.FindCard);
                row.SetTargets(columns, ColumnWidth, ColumnSpacing);
                rows.Add(row);
            }
        }

        private void UpdateHeaders(GameState state)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                PositionDefinition position = state.Content.FindPosition(columns[i]);
                if (position != null)
                    headers[i].ShowStation(state, position);
                else if (columns[i] == AssignmentPlan.RestId)
                    headers[i].ShowRest(state);
                else
                    headers[i].ShowWorkshop(state, state.Content.FindAction(columns[i]));
            }
        }

        private void OnWorkshopHeaderClicked()
        {
            WorkshopRequested?.Invoke();
        }

        private void OnRowDieDragStarted(DieView die)
        {
            dayView.ShowDragPreview(lastState, die.ResidentId, die.DieIndex);
        }

        // Zdejmuje podgląd z kart także po upuszczeniu obok.
        private void OnRowDieDragEnded()
        {
            dayView.Render(lastState);
        }

        private void OnCardDieDropped(DieView die, string targetId)
        {
            DieMoveRequested?.Invoke(die.ResidentId, die.DieIndex, targetId);
        }

        private void OnRowAssignRequested(int residentId, string targetId)
        {
            AssignRequested?.Invoke(residentId, targetId);
        }

        private void OnRowDieMoveRequested(int residentId, int dieIndex, string targetId)
        {
            DieMoveRequested?.Invoke(residentId, dieIndex, targetId);
        }

        private void OnRowRerollRequested(int residentId, int dieIndex)
        {
            RerollRequested?.Invoke(residentId, dieIndex);
        }

        private void OnRowRationToggled(int residentId)
        {
            RationToggled?.Invoke(residentId);
        }
    }
}
