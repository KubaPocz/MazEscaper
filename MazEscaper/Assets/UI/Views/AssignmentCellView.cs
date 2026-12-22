using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedno pole ekranu przydziału (jeden mieszkaniec, jeden cel): kości położone na tym celu, przycisk
    /// "+ wstaw" (kładzie najlepszą pasującą kość) i krótka linia (produkcja, koszt albo status, który blokuje).
    /// W czasie przeciągania kości pole podświetla się, gdy kość może tu trafić, i pokazuje, co da albo czemu nie.
    /// Wejście: id mieszkańca i celu (Setup), stan gry (Refresh, ShowDragPreview).
    /// Zmienia: tylko własne UI; upuszczenie i kliknięcie przekazuje zdarzeniami.
    /// Używane przez: AssignmentRowView (wkłada kości do DiceContainer).
    /// </summary>
    [RequireComponent(typeof(DieDropZone))]
    public class AssignmentCellView : MonoBehaviour
    {
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private Button insertButton;
        [SerializeField] private TMP_Text production;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private Image background;
        [SerializeField] private DieDropZone dropZone;

        public event Action<int, string> InsertClicked;
        public event Action<DieView, string> DieDropped;

        private int residentId;
        private string targetId;

        public string TargetId => targetId;
        public Transform DiceContainer => diceContainer;

        private void Awake()
        {
            insertButton.onClick.AddListener(OnInsertClicked);
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
        }

        public void Setup(int residentId, string targetId)
        {
            this.residentId = residentId;
            this.targetId = targetId;
        }

        public void Refresh(GameState state)
        {
            int assigned = state.Assignments.DiceCount(residentId, targetId);
            bool canInsert = assigned == 0 && AssignmentRules.CanAssignAny(state, residentId, targetId);
            insertButton.gameObject.SetActive(canInsert);
            production.text = UiTooltips.CellLine(state, residentId, targetId);
            tooltip.Text = UiTooltips.Cell(state, residentId, targetId);
            SetHighlight(false);
        }

        // Podgląd na czas przeciągania kości tego mieszkańca: pole, na które może trafić, jest podświetlone
        // i pokazuje plon albo koszt tej kości; pozostałe mówią krótko, czemu nie.
        public void ShowDragPreview(GameState state, int dieIndex)
        {
            if (state.Assignments.TargetOf(residentId, dieIndex) == targetId)
                return;
            AssignBlockReason reason = state.Assignments.IsAssigned(residentId, dieIndex)
                ? AssignmentRules.MoveBlockReason(state, residentId, dieIndex, targetId)
                : AssignmentRules.BlockReason(state, residentId, dieIndex, targetId);
            insertButton.gameObject.SetActive(false);
            production.text = UiTooltips.DropPreview(state, residentId, dieIndex, targetId, reason);
            SetHighlight(reason == AssignBlockReason.None);
        }

        private void SetHighlight(bool on)
        {
            if (on)
                UiSkin.PaintSurface(background, UiColors.DropTarget, UiSkin.RowScale);
            else
                background.color = Color.clear;
        }

        private void OnInsertClicked()
        {
            InsertClicked?.Invoke(residentId, targetId);
        }

        private void OnDropped(DieView die)
        {
            if (die.ResidentId == residentId)
                DieDropped?.Invoke(die, targetId);
        }
    }
}
