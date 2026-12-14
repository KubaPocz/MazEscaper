using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: cały ekran przydziału: nagłówki stanowisk, wiersze mieszkańców, przycisk Cofnij.
    /// Wejście: stan gry (Render, wołany przez GameController po każdej komendzie i zmianie fazy).
    /// Zmienia: tylko własne UI; kliknięcia przekazuje zdarzeniami do kontrolera.
    /// Używane przez: GameController (lista widoków i zdarzenia).
    /// </summary>
    public class AssignmentPanelView : GameView
    {
        private const string RestLabel = "Odpoczynek";

        [SerializeField] private Transform rowContainer;
        [SerializeField] private AssignmentRowView assignmentRowPrefab;
        [SerializeField] private Transform labelContainer;
        [SerializeField] private TMP_Text labelPrefab;
        [SerializeField] public Button undoButton;

        private readonly List<AssignmentRowView> assignmentRows = new List<AssignmentRowView>();
        private readonly List<TMP_Text> labelTexts = new List<TMP_Text>();

        public event Action<int, string> AssignRequested;
        public event Action<int, string> RemoveRequested;
        public event Action<int> EatFirstToggled;

        public override void Render(GameState state)
        {
            EnsureRows(state);
            EnsureLabels(state);

            // Zawsze odświeżamy wiersze i nagłówki, nie tylko przy tworzeniu.
            foreach (var row in assignmentRows)
            {
                row.Refresh(state);
            }
            UpdateLabels(state);
        }

        // Wiersze powstają raz (albo od nowa, gdy zmieni się liczba mieszkańców).
        private void EnsureRows(GameState state)
        {
            if (assignmentRows.Count == state.ResidentCount)
            {
                return;
            }

            foreach (var row in assignmentRows)
            {
                Destroy(row.gameObject);
            }
            assignmentRows.Clear();

            foreach (Resident resident in state.Residents)
            {
                var row = Instantiate(assignmentRowPrefab, rowContainer);
                row.AssignRequested += OnRowAssignRequested;
                row.RemoveRequested += OnRowRemoveRequested;
                row.EatFirstToggled += OnRowEatFirstToggled;
                row.Setup(state, resident);
                assignmentRows.Add(row);
            }
        }

        // Nagłówki: po jednym na stanowisko + jeden na odpoczynek (kolejność jak komórki w wierszu).
        private void EnsureLabels(GameState state)
        {
            int expected = state.Content.Positions.Count + 1;
            if (labelTexts.Count == expected)
            {
                return;
            }

            foreach (var label in labelTexts)
            {
                Destroy(label.gameObject);
            }
            labelTexts.Clear();

            for (int i = 0; i < expected; i++)
            {
                labelTexts.Add(Instantiate(labelPrefab, labelContainer));
            }
        }

        private void UpdateLabels(GameState state)
        {
            var positions = state.Content.Positions;
            for (int i = 0; i < positions.Count; i++)
            {
                var position = positions[i];
                labelTexts[i].text = $"{position.Name} {state.Assignments.PointsOn(position.Id)}/{position.PointLimitPerDay}";
            }
            labelTexts[positions.Count].text = RestLabel;
        }

        private void OnRowAssignRequested(int residentId, string targetId)
        {
            AssignRequested?.Invoke(residentId, targetId);
        }

        private void OnRowRemoveRequested(int residentId, string targetId)
        {
            RemoveRequested?.Invoke(residentId, targetId);
        }

        private void OnRowEatFirstToggled(int residentId)
        {
            EatFirstToggled?.Invoke(residentId);
        }
    }
}