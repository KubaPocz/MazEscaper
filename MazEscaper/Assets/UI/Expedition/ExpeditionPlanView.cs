using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: panel planowania wyprawy obok makiety labiryntu (GDD 3): miejsca na ekipę, taca z wyposażeniem, zagrożenia po drodze
    /// i przycisk wysłania. Osoby przeciąga się z listy osadników, przedmioty z tacy; kliknięcie oddaje je z powrotem.
    /// Wejście: stan gry i ExpeditionDraft; liczby i powody blokady liczy ExpeditionRules.Estimate.
    /// Zmienia: tylko własne UI i szkic (ExpeditionDraft); gotowy plan zgłasza zdarzeniem. Używane przez: GameController.
    /// </summary>
    public class ExpeditionPlanView : GameView
    {
        [SerializeField] private ExpeditionDraft draft;
        [SerializeField] private GameObject card;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private RectTransform infoContainer;
        [SerializeField] private InfoRowView infoPrefab;
        [SerializeField] private RectTransform slotsContainer;
        [SerializeField] private GridLayoutGroup slotsGrid;
        [SerializeField] private float slotsWidth = 368;
        [SerializeField] private float slotTextHeight = 92;
        [SerializeField] private CrewSlotView slotPrefab;
        [SerializeField] private GameObject equipmentBlock;
        [SerializeField] private ItemDropZone trayZone;
        [SerializeField] private Image trayBackground;
        [SerializeField] private RectTransform trayContainer;
        [SerializeField] private GridLayoutGroup trayGrid;
        [SerializeField] private float trayWidth = 347;
        [SerializeField] private float trayTile = 52;
        [SerializeField] private ItemTokenView itemPrefab;
        [SerializeField] private GameObject hazardsBlock;
        [SerializeField] private RectTransform hazardsContainer;
        [SerializeField] private HazardRowView hazardPrefab;
        [SerializeField] private Button reserveButton;
        [SerializeField] private Image reserveBox;
        [SerializeField] private GameObject reserveMark;
        [SerializeField] private TMP_Text reserveCost;
        [SerializeField] private TMP_Text note;
        [SerializeField] private Button sendButton;
        [SerializeField] private TMP_Text sendLabel;

        private const int MaxColumns = 6;
        private const int TrayColumns = 6;
        private const int TrayColumnsDense = 7;

        private readonly List<CrewSlotView> slots = new List<CrewSlotView>();
        private ViewPool<InfoRowView> infoRows;
        private ViewPool<CrewSlotView> slotPool;
        private ViewPool<ItemTokenView> trayItems;
        private ViewPool<HazardRowView> hazardRows;
        private GameState state;
        private ItemTokenView heldItem;

        public event Action<ExpeditionPlan> PlanRequested;

        private void Awake()
        {
            closeButton.onClick.AddListener(draft.Close);
            reserveButton.onClick.AddListener(draft.ToggleReserve);
            sendButton.onClick.AddListener(OnSendClicked);
            trayZone.Dropped += OnTrayDropped;
        }

        private void OnDestroy()
        {
            trayZone.Dropped -= OnTrayDropped;
        }

        private void OnEnable()
        {
            draft.Changed += Refresh;
            PersonDrag.Changed += Refresh;
            if (state != null)
                Refresh();
        }

        private void OnDisable()
        {
            draft.Changed -= Refresh;
            PersonDrag.Changed -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void Refresh()
        {
            Sector target = draft.Target;
            card.SetActive(target != null);
            if (target == null)
                return;
            ExpeditionPlan plan = draft.Plan();
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            title.text = UiExpeditionPlanText.PanelTitle(state, plan);
            ShowNumbers(plan, estimate);
            ShowSlots();
            ShowTray(target);
            List<HazardAnswer> hazards = UiExpeditionPlanText.Hazards(state, plan);
            hazardRows ??= new ViewPool<HazardRowView>(hazardPrefab, hazardsContainer);
            hazardsBlock.SetActive(hazards.Count > 0);
            hazardRows.Show(hazards, (row, answer) => row.Show(answer));
            ShowReserve();
            string text = estimate.CanSend ? UiExpeditionPlanText.Assessment(state, plan, estimate)
                : UiText.Colored(UiColors.WarningHex, UiExpeditionText.BlockReasonText(state, estimate.BlockReason));
            note.gameObject.SetActive(text.Length > 0);
            note.text = text;
            sendButton.interactable = estimate.CanSend;
            UiSkin.PaintSurface(sendButton.image, estimate.CanSend ? UiColors.Primary : UiColors.ControlBorder, UiSkin.RowScale);
            sendLabel.color = estimate.CanSend ? UiColors.Text : UiColors.Muted;
            sendLabel.text = draft.IsEscape ? "Wyrusza cala osada" : "Wyslij ekipe";
        }

        // Przy trzymanej osobie liczby pokazują też, ile będzie z nią.
        private void ShowNumbers(ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            ExpeditionEstimate next = CanTakeHeldPerson() ? ExpeditionRules.Estimate(state, draft.PlanWith(PersonDrag.Current.ResidentId)) : null;
            summary.text = UiExpeditionPlanText.Summary(estimate, next);
            infoRows ??= new ViewPool<InfoRowView>(infoPrefab, infoContainer);
            infoRows.Show(UiExpeditionPlanText.Gains(state, plan, estimate), (row, value) => row.Show(value.caption, value.value));
        }

        private void ShowSlots()
        {
            IReadOnlyList<int> members = draft.Members;
            var residents = new List<Resident>();
            foreach (int id in members)
                residents.Add(AssignmentRules.FindResident(state, id));
            while (!draft.IsEscape && residents.Count < state.Config.MaxCrewSize)
                residents.Add(null);
            float width = SlotWidth(residents.Count);
            slotsGrid.cellSize = new Vector2(width, width + slotTextHeight);
            slotPool ??= new ViewPool<CrewSlotView>(slotPrefab, slotsContainer, OnSlotCreated);
            slotPool.Show(residents, (slot, resident) =>
            {
                slot.SetWidth(width);
                if (resident == null)
                    slot.ShowEmpty();
                else
                    slot.ShowPerson(state, resident, draft.ItemsOf(resident.Id), item => UiWorkshopText.ItemTooltip(state, item),
                        draft.CanEdit, draft.CanEdit && !draft.IsEscape);
            });
            ShowDropTargets();
        }

        // Zwykła ekipa mieści się w rzędzie; uciekająca osada bywa większa, więc miejsca zwężają się, żeby też stała w jednym.
        private float SlotWidth(int count)
        {
            int columns = Mathf.Clamp(count, state.Config.MaxCrewSize, MaxColumns);
            slotsGrid.constraintCount = columns;
            return (slotsWidth - slotsGrid.spacing.x * (columns - 1)) / columns;
        }

        private void ShowDropTargets()
        {
            bool person = CanTakeHeldPerson();
            foreach (CrewSlotView slot in slots)
                slot.SetHighlight(person && !slot.ResidentId.HasValue, heldItem != null && slot.ResidentId.HasValue);
            UiSkin.PaintSurface(trayBackground, heldItem != null && draft.IsPacked(heldItem.ItemId) ? UiColors.DropTarget : UiColors.PanelBorder, UiSkin.RowScale);
        }

        private bool CanTakeHeldPerson()
        {
            PersonTokenView held = PersonDrag.Current;
            return held != null && draft.CanEdit && !draft.Includes(held.ResidentId) && draft.Members.Count < state.Config.MaxCrewSize;
        }

        private void ShowTray(Sector target)
        {
            var free = new List<EquipmentItem>();
            foreach (EquipmentItem item in state.Equipment.All)
            {
                if (!draft.IsPacked(item.Id))
                    free.Add(item);
            }
            equipmentBlock.SetActive(state.Equipment.All.Count > 0);
            trayItems ??= new ViewPool<ItemTokenView>(itemPrefab, trayContainer, token =>
            {
                Listen(token);
                token.Clicked += clicked => draft.GiveToAnyone(clicked.ItemId);
            });
            // Przy wielu rodzajach przedmiotów mniejsze kafelki: panel nie może zejść na przycisk końca dnia.
            int columns = free.Count > TrayColumns ? TrayColumnsDense : TrayColumns;
            float tile = Mathf.Min(trayTile, (trayWidth - trayGrid.spacing.x * (columns - 1)) / columns);
            trayGrid.constraintCount = columns;
            trayGrid.cellSize = new Vector2(tile, tile);
            trayItems.Show(free, (token, item) => token.Bind(item,
                $"{UiExpeditionPlanText.ItemDetail(state, item, target)}\n{UiWorkshopText.ItemTooltip(state, item)}", draft.CanEdit));
            // Pusta taca zostaje: można na nią odłożyć przedmiot.
            trayContainer.gameObject.SetActive(true);
        }

        private void ShowReserve()
        {
            reserveButton.interactable = draft.CanEdit;
            reserveMark.SetActive(draft.Reserve);
            reserveBox.color = draft.Reserve ? UiColors.Primary : UiColors.Muted;
            reserveCost.text = UiExpeditionPlanText.ReserveCost(state.Config);
        }

        private void OnSlotCreated(CrewSlotView slot)
        {
            slots.Add(slot);
            slot.PersonDropped += draft.Put;
            slot.PersonClicked += draft.Remove;
            slot.ItemDropped += draft.Give;
            slot.ItemCreated += token =>
            {
                Listen(token);
                token.Clicked += clicked => draft.Take(clicked.ItemId);
            };
        }

        private void Listen(ItemTokenView token)
        {
            token.DragStarted += held => SetHeldItem(held);
            token.DragEnded += held => SetHeldItem(null);
        }

        private void SetHeldItem(ItemTokenView held)
        {
            heldItem = held;
            if (held == null)
                Refresh();
            else
                ShowDropTargets();
        }

        private void OnTrayDropped(ItemTokenView token)
        {
            draft.Take(token.ItemId);
        }

        private void OnSendClicked()
        {
            ExpeditionPlan plan = draft.Plan();
            if (!ExpeditionRules.Estimate(state, plan).CanSend)
                return;
            draft.Clear();
            PlanRequested?.Invoke(plan);
        }
    }
}
