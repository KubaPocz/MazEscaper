using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna opcja w oknie decyzji: nazwa z wymaganiem kości, pewny skutek, pole na kości z puli z przyciskiem
    /// "+ wstaw" (najtańszy zestaw), ile jeszcze brakuje i przycisk Zatwierdz. Opcja bez kości ma sam przycisk.
    /// Wejście: Bind (stan, wyprawa, opcja, położone kości); w czasie przeciągania ShowDragPreview.
    /// Zmienia: tylko własne UI; upuszczenie i kliknięcia przekazuje zdarzeniami (id opcji).
    /// Używane przez: ExpeditionDecisionView (wkłada kości do DiceContainer).
    /// </summary>
    [RequireComponent(typeof(DieDropZone))]
    public class DecisionOptionView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private DieDropZone dropZone;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private Button insertButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button confirmButton;

        public event Action<string> InsertClicked;
        public event Action<string> ConfirmClicked;
        public event Action<DieView, string> DieDropped;

        private DiceRequirement requirement = DiceRequirement.None;
        private bool available;

        public string OptionId { get; private set; }
        public Transform DiceContainer => diceContainer;

        private void Awake()
        {
            insertButton.onClick.AddListener(() => InsertClicked?.Invoke(OptionId));
            confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke(OptionId));
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
        }

        public void Bind(GameState state, Expedition expedition, ExpeditionOptionDefinition option, IReadOnlyList<int> placed)
        {
            OptionId = option.Id;
            requirement = ExpeditionDiceRules.Requirement(state, expedition, option);
            ExpeditionChoiceBlockReason possible = ExpeditionEventRules.OptionBlockReason(state, expedition, option);
            available = possible != ExpeditionChoiceBlockReason.CrewTooSmall;
            bool needsDice = requirement.Kind != DiceRequirementKind.None;

            label.text = UiExpeditionText.OptionLabel(state, expedition, option);
            tooltip.Text = UiExpeditionText.OptionTooltip(state, expedition, option);
            diceContainer.gameObject.SetActive(needsDice && placed.Count > 0);
            insertButton.gameObject.SetActive(needsDice && placed.Count == 0 && possible == ExpeditionChoiceBlockReason.None);
            statusText.text = UiExpeditionText.OptionStatus(option, requirement,
                ExpeditionDiceRules.Values(expedition.Dice, placed), possible);
            confirmButton.interactable =
                ExpeditionEventRules.BlockReason(state, expedition.Id, option.Id, placed) == ExpeditionChoiceBlockReason.None;
            SetHighlight(false);
        }

        // Opcja, na którą przeciągana kość może iść, dostaje niebieską obwódkę (jak pola w osadzie).
        public void ShowDragPreview(int value)
        {
            SetHighlight(available && requirement.Accepts(value));
        }

        private void SetHighlight(bool on)
        {
            UiSkin.PaintSurface(background, on ? UiColors.DropTarget : UiColors.ControlBorder, UiSkin.RowScale);
        }

        private void OnDropped(DieView die)
        {
            DieDropped?.Invoke(die, OptionId);
        }
    }
}
