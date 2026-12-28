using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedno pole tabeli przydziału (osadnik i cel): położone kości, puste miejsce "+" (kliknięcie kładzie najlepszą pasującą kość),
    /// ikonka statusu, który blokuje, albo kreska, gdy dziś nic tu nie położy.
    /// W czasie przeciągania kości pole podświetla się, gdy kość może tu trafić, i pokazuje, co da albo czemu nie.
    /// Wejście: id mieszkańca i celu (Setup), stan gry (Refresh, ShowDragPreview).
    /// Zmienia: tylko własne UI; upuszczenie i kliknięcie przekazuje zdarzeniami.
    /// Używane przez: AssignmentRowView (wkłada kości do DiceContainer).
    /// </summary>
    [RequireComponent(typeof(DieDropZone))]
    public class AssignmentCellView : MonoBehaviour, IDicePlace
    {
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private Button insertButton;
        [SerializeField] private TMP_Text note;
        [SerializeField] private TMP_Text preview;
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
            bool empty = state.Assignments.DiceCount(residentId, targetId) == 0;
            AssignBlockReason reason = AssignmentRules.BlockReasonAny(state, residentId, targetId);
            bool open = empty && IsOpen(reason);
            insertButton.gameObject.SetActive(open);
            SetNote(!empty || open ? "" : UiTooltips.CellNote(state, residentId, targetId));
            preview.text = "";
            tooltip.Text = UiTooltips.Cell(state, residentId, targetId);
            SetHighlight(false);
        }

        // Miejsce jest otwarte także bez wolnych kości: można tu przenieść kość z innego pola.
        private static bool IsOpen(AssignBlockReason reason)
        {
            return reason == AssignBlockReason.None || reason == AssignBlockReason.NoFreeDice;
        }

        public void ShowDragPreview(GameState state, int draggedResidentId, int dieIndex)
        {
            if (draggedResidentId != residentId || state.Assignments.TargetOf(residentId, dieIndex) == targetId)
                return;
            AssignBlockReason reason = AssignmentRules.DropBlockReason(state, residentId, dieIndex, targetId);
            insertButton.gameObject.SetActive(false);
            SetNote("");
            preview.text = UiTooltips.DropPreview(state, residentId, dieIndex, targetId, reason);
            SetHighlight(reason == AssignBlockReason.None);
        }

        // Pusty tekst też łapie promienie i zasłaniałby środek kości leżących na polu, więc znika cały obiekt.
        private void SetNote(string text)
        {
            note.text = text;
            note.gameObject.SetActive(text.Length > 0);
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
