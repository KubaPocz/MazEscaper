using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran labiryntu i planowania wyprawy (GDD 3, 10.1): mapa sektorów z widocznymi przejściami,
    /// wybór celu, rodzaju misji, ekipy i zapasu na dodatkowy dzień; ocena planu (czas, dni, zapasy, ryzyko,
    /// łup) i powód blokady z ExpeditionRules. Gdy wyprawa już jest: jej stan i odwołanie przed wymarszem.
    /// Szkic planu (cel, misja, ekipa) to stan tego widoku, nie gry: liczy i sprawdza go Core.
    /// Zmienia: tylko własne UI. Decyzje wysyła zdarzeniami (PlanRequested, CancelRequested) do GameController.
    /// </summary>
    public class ExpeditionPanelView : GameView
    {
        private const float CellSize = 96f;
        private const float CellGap = 24f;
        private const float PassageThickness = 14f;
        private static readonly Color PassageColor = new Color32(0x7A, 0x86, 0x94, 0xFF);

        [SerializeField] private RectTransform grid;
        [SerializeField] private SectorCellView cellPrefab;
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private Button mappingButton;
        [SerializeField] private Button gatheringButton;
        [SerializeField] private GameObject planningControls;
        [SerializeField] private TMP_Text membersTitle;
        [SerializeField] private RectTransform membersContainer;
        [SerializeField] private Button memberPrefab;
        [SerializeField] private Button reserveButton;
        [SerializeField] private TMP_Text summaryCaption;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private RectTransform optionsContainer;
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private Button sendButton;

        public event Action<ExpeditionPlan> PlanRequested;
        public event Action<int> CancelRequested;
        public event Action<int, string> OptionChosen;

        private readonly Dictionary<GridPosition, SectorCellView> cells = new Dictionary<GridPosition, SectorCellView>();
        private readonly List<(Sector sector, Direction direction, GameObject view)> passages = new List<(Sector, Direction, GameObject)>();
        private readonly List<(int residentId, Button button)> memberButtons = new List<(int, Button)>();
        private readonly List<Button> optionButtons = new List<Button>();

        private GameState state;
        private GridPosition? selected;
        private MissionType mission;
        private readonly List<int> members = new List<int>();
        private bool reserve;

        private void Awake()
        {
            mappingButton.onClick.AddListener(() => SetMission(MissionType.Mapping));
            gatheringButton.onClick.AddListener(() => SetMission(MissionType.Gathering));
            reserveButton.onClick.AddListener(() => { reserve = !reserve; Refresh(); });
            sendButton.onClick.AddListener(OnSendClicked);
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            EnsureGrid();
            EnsureMembers();
            Refresh();
        }

        private void EnsureGrid()
        {
            Labyrinth labyrinth = state.Labyrinth;
            if (cells.Count == labyrinth.Size * labyrinth.Size)
                return;

            // Przejścia pod komórkami: tworzone raz dla każdego istniejącego, widoczne dopiero, gdy coś o nich wiadomo.
            foreach (Sector sector in labyrinth.All)
            {
                foreach (Direction direction in new[] { Direction.East, Direction.South })
                {
                    if (labyrinth.Neighbor(sector, direction) != null)
                        passages.Add((sector, direction, CreatePassage(sector.Position, direction)));
                }
            }

            foreach (Sector sector in labyrinth.All)
            {
                SectorCellView cell = Instantiate(cellPrefab, grid);
                var rect = (RectTransform)cell.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(CellSize, CellSize);
                rect.anchoredPosition = CellOrigin(sector.Position);
                cell.name = "Sector_" + sector.Label;
                cell.Setup(sector.Position);
                cell.Clicked += OnSectorClicked;
                cells[sector.Position] = cell;
            }
        }

        private GameObject CreatePassage(GridPosition from, Direction direction)
        {
            var go = new GameObject($"Passage_{from.Label}_{direction}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(grid, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            Vector2 origin = CellOrigin(from);
            bool east = direction == Direction.East;
            rect.sizeDelta = east ? new Vector2(CellGap + 8f, PassageThickness) : new Vector2(PassageThickness, CellGap + 8f);
            rect.anchoredPosition = east
                ? origin + new Vector2(CellSize + CellGap / 2f, -CellSize / 2f)
                : origin + new Vector2(CellSize / 2f, -CellSize - CellGap / 2f);
            var image = go.GetComponent<Image>();
            image.color = PassageColor;
            image.raycastTarget = false;
            return go;
        }

        private static Vector2 CellOrigin(GridPosition position)
        {
            return new Vector2(position.X * (CellSize + CellGap), -position.Y * (CellSize + CellGap));
        }

        private void EnsureMembers()
        {
            if (memberButtons.Count == state.Residents.Count)
                return;
            foreach ((int _, Button button) in memberButtons)
                Destroy(button.gameObject);
            memberButtons.Clear();
            members.RemoveAll(id => AssignmentRules.FindResident(state, id) == null);
            foreach (Resident resident in state.Residents)
            {
                Button button = Instantiate(memberPrefab, membersContainer);
                int id = resident.Id;
                button.onClick.AddListener(() => ToggleMember(id));
                memberButtons.Add((id, button));
            }
        }

        private void Refresh()
        {
            if (state == null)
                return;
            Labyrinth labyrinth = state.Labyrinth;
            Expedition active = ExpeditionRules.FindActive(state);

            foreach (Sector sector in labyrinth.All)
                cells[sector.Position].Show(state, sector, selected == sector.Position, active);
            foreach ((Sector sector, Direction direction, GameObject view) in passages)
                view.SetActive(LabyrinthRules.IsPassageVisible(labyrinth, sector, direction));

            if (active != null)
            {
                ShowActive(active);
                return;
            }

            SetPlanningControlsVisible(true);
            ShowOptions(null, null);
            summaryCaption.text = UiStyle.Caption("Ocena wyprawy");
            ExpeditionPlan plan = selected.HasValue ? new ExpeditionPlan(mission, selected.Value, members, reserve) : null;
            ExpeditionEstimate estimate = plan != null ? ExpeditionRules.Estimate(state, plan) : null;
            int departure = state.CurrentDay + 1;
            int lastDay = estimate != null ? departure + estimate.Days - 1 : departure;

            RefreshMembers(departure, lastDay);
            SetLabel(reserveButton, $"Zapas na dodatkowy dzien: {(reserve ? "tak" : "nie")}", reserve);
            reserveButton.interactable = state.Phase == Phase.Evening;
            SetSendButton("Wyslij wyprawe", estimate != null && estimate.CanSend);

            membersTitle.text = UiStyle.Caption($"Ekipa {members.Count}/{state.Config.MaxCrewSize}")
                + "  " + UiStyle.Secondary($"(co najmniej {state.Config.MinCrewSize})");

            if (plan == null)
            {
                targetText.text = UiStyle.Key("Wybierz cel") + "\n"
                    + UiStyle.Secondary("Kliknij sektor na mapie: ? mozna zmapowac, znany mozna przeszukac.");
                mappingButton.interactable = gatheringButton.interactable = false;
                SetLabel(mappingButton, "Mapowanie", false);
                SetLabel(gatheringButton, "Zbieranie", false);
                summaryText.text = "";
                reasonText.text = state.Phase == Phase.Evening
                    ? ""
                    : UiStyle.Secondary(UiExpeditionText.BlockReasonText(state, ExpeditionBlockReason.NotEveningPhase));
                return;
            }

            Sector target = labyrinth.Get(plan.Target);
            targetText.text = UiExpeditionText.TargetHeader(state, target);
            mappingButton.interactable = !target.IsKnown;
            gatheringButton.interactable = target.IsKnown && target.LootRemaining > 0;
            bool escape = mission == MissionType.Escape;
            SetLabel(mappingButton, escape ? "Ucieczka" : "Mapowanie", mission == MissionType.Mapping || escape);
            SetLabel(gatheringButton, "Zbieranie", mission == MissionType.Gathering);
            if (escape)
                mappingButton.interactable = false;

            bool routeKnown = estimate.BlockReason != ExpeditionBlockReason.TargetUnreachable
                && estimate.BlockReason != ExpeditionBlockReason.UnknownTarget
                && estimate.BlockReason != ExpeditionBlockReason.TargetIsBase;
            summaryText.text = routeKnown ? UiExpeditionText.Estimate(state, plan, estimate) : "";
            reasonText.text = estimate.CanSend
                ? ""
                : UiText.Colored(UiColors.DangerHex, UiExpeditionText.BlockReasonText(state, estimate.BlockReason));
        }

        private void ShowActive(Expedition active)
        {
            SetPlanningControlsVisible(false);
            targetText.text = UiExpeditionText.TargetHeader(state, state.Labyrinth.Get(active.Target));
            string history = UiExpeditionText.History(active);
            string historyBlock = history.Length > 0 ? $"\n\n<size={UiStyle.SecondarySize}>{history}</size>" : "";

            // Decyzja w trakcie dnia (GDD 7.1): opcje zamiast przycisku wyprawy, dzień czeka na wybór.
            ExpeditionEventInstance pending = state.Phase != Phase.Evening && active.IsAwayOn(state.CurrentDay)
                ? active.PendingEvent : null;
            if (pending != null)
            {
                summaryCaption.text = UiStyle.Caption("Decyzja") + "  " + UiStyle.Secondary("ekipa czeka na rozkaz");
                summaryText.text = UiExpeditionText.Decision(state, active, pending) + historyBlock;
                ShowOptions(active, pending);
                reasonText.text = UiStyle.Secondary("Dzien skonczysz po decyzji. Najedz na opcje, zeby zobaczyc skutki.");
                sendButton.gameObject.SetActive(false);
                return;
            }

            ShowOptions(null, null);
            summaryCaption.text = UiStyle.Caption("Wyprawa");
            summaryText.text = UiExpeditionText.ActiveExpedition(state, active) + historyBlock;
            bool canCancel = state.Phase == Phase.Evening && CancelExpeditionCommand.CanCancel(state, active);
            reasonText.text = UiStyle.Secondary(canCancel
                ? "Odwolanie oddaje zapasy do magazynu."
                : "Kolejna wyprawa po powrocie ekipy.");
            SetSendButton(canCancel ? "Odwolaj wyprawe" : "Wyprawa w toku", canCancel);
        }

        private void SetPlanningControlsVisible(bool visible)
        {
            planningControls.SetActive(visible);
        }

        private void RefreshMembers(int departure, int lastDay)
        {
            bool evening = state.Phase == Phase.Evening;
            foreach ((int residentId, Button button) in memberButtons)
            {
                Resident resident = AssignmentRules.FindResident(state, residentId);
                bool chosen = members.Contains(residentId);
                bool canJoin = ExpeditionRules.CanJoin(state, residentId, departure, lastDay);
                button.interactable = evening && (chosen || canJoin);
                SetLabel(button, MemberText(resident, canJoin), chosen);
                TooltipTrigger tooltip = button.GetComponent<TooltipTrigger>();
                if (tooltip != null)
                    tooltip.Text = UiTooltips.Resident(state, resident);
            }
        }

        private string MemberText(Resident resident, bool canJoin)
        {
            string text = $"<b>{resident.Name}</b>";
            if (resident.Trait != null)
                text += "  " + UiStyle.Secondary(resident.Trait.Name);
            var statuses = new List<string>();
            foreach (ResidentStatus status in resident.Statuses)
                statuses.Add(UiText.StatusCompact(status));
            if (statuses.Count > 0)
                text += $"  <size={UiStyle.SecondarySize}>{string.Join(" ", statuses)}</size>";
            if (!canJoin)
            {
                StatusDefinition blocking = ExpeditionRules.BlockingStatus(resident);
                text += "  " + UiStyle.Secondary(blocking != null ? $"(nie moze: {blocking.Name})" : "(na wyprawie)");
            }
            return text;
        }

        private static void SetLabel(Button button, string text, bool on)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
            if (button.targetGraphic != null)
                button.targetGraphic.color = on ? UiColors.ToggleOn : UiColors.ToggleOff;
        }

        // Przyciski opcji zdarzenia (pula z prefabu członka ekipy); null = brak decyzji.
        private void ShowOptions(Expedition expedition, ExpeditionEventInstance pending)
        {
            int count = pending != null ? pending.Definition.Options.Count : 0;
            optionsContainer.gameObject.SetActive(count > 0);
            while (optionButtons.Count < count)
            {
                Button button = Instantiate(memberPrefab, optionsContainer);
                int index = optionButtons.Count;
                button.onClick.AddListener(() => OnOptionClicked(index));
                optionButtons.Add(button);
            }
            for (int i = 0; i < optionButtons.Count; i++)
            {
                Button button = optionButtons[i];
                button.gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                ExpeditionOptionDefinition option = pending.Definition.Options[i];
                SetLabel(button, UiExpeditionText.OptionLabel(state, expedition, option), false);
                button.interactable = true;
                TooltipTrigger tooltip = button.GetComponent<TooltipTrigger>();
                if (tooltip != null)
                    tooltip.Text = UiExpeditionText.OptionTooltip(state, pending, option);
            }
        }

        private void OnOptionClicked(int index)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            ExpeditionEventInstance pending = active != null ? active.PendingEvent : null;
            if (pending == null || index >= pending.Definition.Options.Count)
                return;
            string optionId = pending.Definition.Options[index].Id;
            if (ExpeditionEventRules.BlockReason(state, active.Id, optionId) == ExpeditionChoiceBlockReason.None)
                OptionChosen?.Invoke(active.Id, optionId);
        }

        private void SetSendButton(string text, bool interactable)
        {
            sendButton.gameObject.SetActive(true);
            TMP_Text label = sendButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
            sendButton.interactable = interactable;
        }

        private void OnSectorClicked(GridPosition position)
        {
            Sector sector = state.Labyrinth.Get(position);
            if (sector == null || sector.IsBase)
            {
                selected = null;
            }
            else
            {
                selected = position;
                mission = ExpeditionRules.DefaultMission(state, sector);
            }
            Refresh();
        }

        private void SetMission(MissionType value)
        {
            mission = value;
            Refresh();
        }

        private void ToggleMember(int residentId)
        {
            if (!members.Remove(residentId))
                members.Add(residentId);
            Refresh();
        }

        private void OnSendClicked()
        {
            Expedition active = ExpeditionRules.FindActive(state);
            if (active != null)
            {
                if (CancelExpeditionCommand.CanCancel(state, active))
                    CancelRequested?.Invoke(active.Id);
                return;
            }
            if (!selected.HasValue)
                return;

            var plan = new ExpeditionPlan(mission, selected.Value, members, reserve);
            if (!ExpeditionRules.Estimate(state, plan).CanSend)
                return;
            members.Clear();
            reserve = false;
            selected = null;
            PlanRequested?.Invoke(plan);
        }
    }
}
