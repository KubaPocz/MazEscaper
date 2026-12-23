using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna opcja w oknie decyzji: nazwa i czym się płaci, pewny skutek, pole na kości albo osobę z przyciskiem
    /// "+ wstaw" (najtańszy zestaw, najlepsza osoba), ile brakuje albo ile to kosztuje i przycisk Zatwierdz. Opcja za czas ma sam przycisk.
    /// Wejście: Bind (stan, wyprawa, opcja, położone kości i osoba); w czasie przeciągania ShowDragPreview, ShowPersonPreview.
    /// Zmienia: tylko własne UI; upuszczenie i kliknięcia przekazuje zdarzeniami (id opcji).
    /// Używane przez: ExpeditionDecisionView (wkłada kości do DiceContainer, osobę do PersonContainer).
    /// </summary>
    [RequireComponent(typeof(DieDropZone), typeof(PersonDropZone))]
    public class DecisionOptionView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private DieDropZone dropZone;
        [SerializeField] private PersonDropZone personDropZone;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private RectTransform personContainer;
        [SerializeField] private Button insertButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button confirmButton;

        public event Action<string> InsertClicked;
        public event Action<string> ConfirmClicked;
        public event Action<DieView, string> DieDropped;
        public event Action<PersonTokenView, string> PersonDropped;

        private DiceRequirement requirement = DiceRequirement.None;
        private bool available;
        private List<Resident> able = new List<Resident>();

        public string OptionId { get; private set; }
        public Transform DiceContainer => diceContainer;
        public Transform PersonContainer => personContainer;

        private void Awake()
        {
            insertButton.onClick.AddListener(() => InsertClicked?.Invoke(OptionId));
            confirmButton.onClick.AddListener(() => ConfirmClicked?.Invoke(OptionId));
            dropZone.Dropped += OnDropped;
            personDropZone.Dropped += OnPersonDropped;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= OnDropped;
            personDropZone.Dropped -= OnPersonDropped;
        }

        public void Bind(GameState state, Expedition expedition, ExpeditionOptionDefinition option, IReadOnlyList<int> placed,
            Resident actor)
        {
            OptionId = option.Id;
            requirement = ExpeditionDiceRules.Requirement(state, expedition, option);
            ExpeditionChoiceBlockReason possible = ExpeditionEventRules.OptionBlockReason(state, expedition, option);
            available = possible != ExpeditionChoiceBlockReason.CrewTooSmall;
            able = ExpeditionEventRules.AbleMembers(state, expedition, option);
            bool needsDice = requirement.Kind != DiceRequirementKind.None;

            label.text = UiExpeditionText.OptionLabel(state, expedition, option);
            tooltip.Text = UiExpeditionText.OptionTooltip(state, expedition, option);
            diceContainer.gameObject.SetActive(needsDice && placed.Count > 0);
            personContainer.gameObject.SetActive(actor != null);
            bool empty = needsDice ? placed.Count == 0 : option.NeedsMember && actor == null;
            insertButton.gameObject.SetActive(empty && possible == ExpeditionChoiceBlockReason.None);
            statusText.text = UiExpeditionText.OptionStatus(state, expedition.PendingEvent.Definition, option, requirement,
                ExpeditionDiceRules.Values(expedition.Dice, placed), actor, possible);
            confirmButton.interactable =
                ExpeditionEventRules.BlockReason(state, expedition.Id, option.Id, placed, actor?.Id) == ExpeditionChoiceBlockReason.None;
            SetHighlight(false);
        }

        // Opcja, na którą przeciągana kość może iść, dostaje niebieską obwódkę (jak pola w osadzie).
        public void ShowDragPreview(int value)
        {
            SetHighlight(available && requirement.Accepts(value));
        }

        // To samo dla przeciąganej osoby: tylko opcje, którymi może się zająć.
        public void ShowPersonPreview(int residentId)
        {
            SetHighlight(available && able.Exists(member => member.Id == residentId));
        }

        private void SetHighlight(bool on)
        {
            UiSkin.PaintSurface(background, on ? UiColors.DropTarget : UiColors.ControlBorder, UiSkin.RowScale);
        }

        private void OnDropped(DieView die)
        {
            DieDropped?.Invoke(die, OptionId);
        }

        private void OnPersonDropped(PersonTokenView person)
        {
            PersonDropped?.Invoke(person, OptionId);
        }
    }
}
