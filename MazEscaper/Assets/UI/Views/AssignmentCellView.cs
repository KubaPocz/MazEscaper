using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna komórka ekranu przydziału (jeden mieszkaniec, jeden cel): liczba punktów, przyciski + i −.
    /// Wejście: id mieszkańca i celu (Setup), stan gry (Refresh).
    /// Zmienia: tylko własne UI (tekst i interactable), stanu gry nie.
    /// Używane przez: AssignmentRowView.
    /// </summary>
    public class AssignmentCellView : MonoBehaviour
    {
        [SerializeField] private TMP_Text points;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button minusButton;

        public event Action<int, string> PlusClicked;
        public event Action<int, string> MinusClicked;

        private int residentId;
        private string targetId;

        private void Awake()
        {
            plusButton.onClick.AddListener(OnPlusButtonClicked);
            minusButton.onClick.AddListener(OnMinusButtonClicked);
        }

        public void Setup(int residentId, string targetId)
        {
            this.residentId = residentId;
            this.targetId = targetId;
        }

        public void Refresh(GameState state)
        {
            points.text = state.Assignments.GetPoints(residentId, targetId).ToString();
            plusButton.interactable = AssignmentRules.CanAssign(state, residentId, targetId);
            minusButton.interactable = AssignmentRules.CanRemove(state, residentId, targetId);
        }

        private void OnPlusButtonClicked()
        {
            PlusClicked?.Invoke(residentId, targetId);
            Debug.Log("Plus button clicked");
        }

        private void OnMinusButtonClicked()
        {
            MinusClicked?.Invoke(residentId, targetId);
            Debug.Log("Minus button clicked");
        }
    }
}