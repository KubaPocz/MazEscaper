using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna komórka ekranu przydziału (jeden mieszkaniec, jeden cel): liczba punktów, przyciski + i −,
    /// pod nimi krótka linia (produkcja "baza +premia" i ryzyko, powód blokady albo efekt odpoczynku)
    /// i podpowiedź z pełnym rozbiciem po najechaniu.
    /// Wejście: id mieszkańca i celu (Setup), stan gry (Refresh).
    /// Zmienia: tylko własne UI (tekst i interactable), stanu gry nie.
    /// Używane przez: AssignmentRowView.
    /// </summary>
    public class AssignmentCellView : MonoBehaviour
    {
        [SerializeField] private TMP_Text points;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button minusButton;
        [SerializeField] private TMP_Text production;
        [SerializeField] private TooltipTrigger tooltip;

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
            // Zero wyciszone: wzrok ma trafiać na to, co przydzielone.
            int assigned = state.Assignments.GetPoints(residentId, targetId);
            points.text = assigned == 0 ? UiText.Colored(UiColors.MutedHex, "0") : assigned.ToString();
            SetButton(plusButton, AssignmentRules.CanAssign(state, residentId, targetId));
            SetButton(minusButton, AssignmentRules.CanRemove(state, residentId, targetId));
            production.text = UiTooltips.CellLine(state, residentId, targetId);
            tooltip.Text = UiTooltips.Cell(state, residentId, targetId);
        }

        // Niedostępny przycisk blednie razem z napisem (Button przyciemnia tylko tło).
        private static void SetButton(Button button, bool interactable)
        {
            button.interactable = interactable;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.alpha = interactable ? 1f : 0.25f;
        }

        private void OnPlusButtonClicked()
        {
            PlusClicked?.Invoke(residentId, targetId);
        }

        private void OnMinusButtonClicked()
        {
            MinusClicked?.Invoke(residentId, targetId);
        }
    }
}