using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta panelu "Dzis w osadzie": ikona, tytuł, wymaganie, skutek i miejsce na kości z prawej.
    /// Kość dowolnego osadnika można na nią upuścić; w czasie przeciągania karta mówi, czy ta kość pasuje.
    /// Zmienia: tylko własne UI; upuszczenie zgłasza zdarzeniem. Używane przez: SettlementDayView.
    /// </summary>
    [RequireComponent(typeof(DieDropZone))]
    public class DayCardView : MonoBehaviour, IDicePlace
    {
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text detail;
        [SerializeField] private TMP_Text effect;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private GameObject slot;
        [SerializeField] private TMP_Text slotLabel;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private DieDropZone dropZone;

        private DayCard card;

        public event Action<DieView, string> DieDropped;

        public string TargetId => card.TargetId;
        public Transform DiceContainer => diceContainer;

        private void Awake()
        {
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
        }

        public void Show(DayCard card)
        {
            this.card = card;
            icon.sprite = UiItemIcons.Get(card.IconId);
            title.text = card.Title;
            detail.text = card.Detail;
            tooltip.Text = card.Tooltip;
            Color accent = card.Blocked ? UiColors.Muted : card.Tone == CardTone.Warning ? UiColors.Warning
                : card.Tone == CardTone.Good ? UiColors.Good : UiColors.Text;
            icon.color = accent;
            title.color = accent;
            ShowEffect(card.Effect);
            slot.SetActive(card.HasRoom && !card.Blocked);
            slotLabel.text = card.SlotLabel;
            Paint(UiColors.ControlBorder);
        }

        public void ShowDragPreview(GameState state, int residentId, int dieIndex)
        {
            if (card.TargetId == null || state.Assignments.TargetOf(residentId, dieIndex) == card.TargetId)
                return;
            AssignBlockReason reason = AssignmentRules.DropBlockReason(state, residentId, dieIndex, card.TargetId);
            if (reason == AssignBlockReason.None)
                Paint(UiColors.Primary);
            else
                ShowEffect(UiText.Colored(UiColors.MutedHex, UiTooltips.DropPreview(state, residentId, dieIndex, card.TargetId, reason)));
        }

        private void ShowEffect(string text)
        {
            effect.gameObject.SetActive(text.Length > 0);
            effect.text = text;
        }

        private void Paint(Color borderColor)
        {
            UiSkin.PaintOutlined(border, fill, borderColor, UiColors.Row, UiSkin.RowScale);
        }

        private void OnDropped(DieView die)
        {
            if (card.TargetId != null)
                DieDropped?.Invoke(die, card.TargetId);
        }
    }
}
