using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna opcja w oknie decyzji: nazwa, pod nią pewny skutek i czym się płaci, a po prawej miejsce na osobę albo kości,
    /// przedmiot, który się zużyje, i przycisk. "+" w pustym miejscu wstawia najlepszą osobę albo najtańszy zestaw kości,
    /// kliknięcie osoby ją zdejmuje. Opcja, której ekipa nie może wybrać, nie ma przycisku, tylko powód.
    /// Wejście: Bind (stan, wyprawa, opcja, położone kości i osoba); w czasie przeciągania ShowDragPreview, ShowPersonPreview.
    /// Zmienia: tylko własne UI; upuszczenie i kliknięcia przekazuje zdarzeniami (id opcji).
    /// Używane przez: ExpeditionDecisionView (wkłada kości do DiceContainer).
    /// </summary>
    [RequireComponent(typeof(DieDropZone), typeof(PersonDropZone))]
    public class DecisionOptionView : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private DieDropZone dropZone;
        [SerializeField] private PersonDropZone personDropZone;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private TMP_Text label;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private GameObject itemBox;
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text itemUses;
        [SerializeField] private Button slotButton;
        [SerializeField] private Image slotFrame;
        [SerializeField] private PortraitView actorPortrait;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;

        public event Action<string> InsertClicked;
        public event Action<string> ActorRemoved;
        public event Action<string> ConfirmClicked;
        public event Action<DieView, string> DieDropped;
        public event Action<PersonTokenView, string> PersonDropped;

        private DiceRequirement requirement = DiceRequirement.None;
        private bool available;
        private bool hasActor;
        private bool chosen;
        private List<Resident> able = new List<Resident>();

        public string OptionId { get; private set; }
        public Transform DiceContainer => diceContainer;

        private void Awake()
        {
            slotButton.onClick.AddListener(OnSlotClicked);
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
            hasActor = actor != null;
            bool needsDice = requirement.Kind != DiceRequirementKind.None;
            bool needsAnswer = needsDice || option.NeedsMember;
            bool allowed = possible == ExpeditionChoiceBlockReason.None;
            chosen = needsAnswer && (hasActor || placed.Count > 0);

            string status = UiExpeditionText.OptionStatus(state, expedition, option, requirement,
                ExpeditionDiceRules.Values(expedition.Dice, placed), actor, possible);
            label.text = UiExpeditionText.OptionLabel(state, expedition, option, status);
            label.color = allowed ? UiColors.Text : UiColors.Muted;
            tooltip.Text = UiExpeditionText.OptionTooltip(state, expedition, option);
            diceContainer.gameObject.SetActive(needsDice && placed.Count > 0);
            slotButton.gameObject.SetActive(allowed && (needsDice ? placed.Count == 0 : option.NeedsMember));
            slotFrame.enabled = !hasActor;
            actorPortrait.gameObject.SetActive(hasActor);
            if (hasActor)
                actorPortrait.Show(UiPortraits.Of(state, actor.Id));
            ShowItem(option.NeedsEquipment ? EquipmentRules.Solver(expedition, option) : null);

            confirmButton.gameObject.SetActive(allowed && (!needsAnswer || chosen));
            confirmButton.interactable =
                ExpeditionEventRules.BlockReason(state, expedition.Id, option.Id, placed, actor?.Id) == ExpeditionChoiceBlockReason.None;
            confirmLabel.text = needsAnswer ? "Zatwierdz" : "Wybierz";
            UiSkin.PaintSurface(confirmButton.image, needsAnswer ? UiColors.Primary : UiColors.ControlBorder, UiSkin.RowScale);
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

        private void ShowItem(EquipmentSolution solution)
        {
            itemBox.SetActive(solution != null);
            if (solution == null)
                return;
            itemIcon.sprite = UiItemIcons.Get(solution.Item.Definition.Id);
            itemUses.text = solution.Item.UsesLeft.ToString();
        }

        private void SetHighlight(bool on)
        {
            UiSkin.PaintOutlined(border, fill, on || chosen ? UiColors.Primary : UiColors.ControlBorder,
                chosen ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
        }

        private void OnSlotClicked()
        {
            if (hasActor)
                ActorRemoved?.Invoke(OptionId);
            else
                InsertClicked?.Invoke(OptionId);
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
