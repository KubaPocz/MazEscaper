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
    /// wybór celu, rodzaju misji, ekipy, zapasu na dodatkowy dzień i wyposażenia; ocena planu (czas, dni, zapasy, kości,
    /// łup) i powód blokady z ExpeditionRules. Gdy wyprawa już jest: jej stan i odwołanie przed wymarszem.
    /// Szkic planu (cel, misja, ekipa, wyposażenie) to stan tego widoku, nie gry: liczy i sprawdza go Core.
    /// Decyzje w trakcie wyprawy są w osobnym oknie (ExpeditionDecisionView), nie na mapie.
    /// Zmienia: tylko własne UI. Decyzje wysyła zdarzeniami (PlanRequested, CancelRequested) do GameController.
    /// </summary>
    public class ExpeditionPanelView : GameView
    {
        private const float CellSize = 88f;
        private const float CellGap = 20f;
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
        [SerializeField] private CrewTileView memberPrefab;
        [SerializeField] private Button reserveButton;
        [SerializeField] private TMP_Text equipmentTitle;
        [SerializeField] private RectTransform equipmentContainer;
        [SerializeField] private Button equipmentPrefab;
        [SerializeField] private TMP_Text summaryCaption;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private Button sendButton;

        public event Action<ExpeditionPlan> PlanRequested;
        public event Action<int> CancelRequested;

        private readonly Dictionary<GridPosition, SectorCellView> cells = new Dictionary<GridPosition, SectorCellView>();
        private readonly List<(Sector sector, Direction direction, GameObject view)> passages = new List<(Sector, Direction, GameObject)>();
        private readonly List<(int residentId, CrewTileView tile)> memberTiles = new List<(int, CrewTileView)>();

        private GameState state;
        private GridPosition? selected;
        private MissionType mission;
        private readonly List<int> members = new List<int>();
        private bool reserve;
        private readonly List<int> equipment = new List<int>();
        private readonly List<(int itemId, Button button)> equipmentButtons = new List<(int, Button)>();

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
            EnsureEquipment();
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
            if (memberTiles.Count == state.Residents.Count)
                return;
            foreach ((int _, CrewTileView tile) in memberTiles)
                Destroy(tile.gameObject);
            memberTiles.Clear();
            members.RemoveAll(id => AssignmentRules.FindResident(state, id) == null);
            foreach (Resident resident in state.Residents)
            {
                CrewTileView tile = Instantiate(memberPrefab, membersContainer);
                int id = resident.Id;
                tile.Clicked += () => ToggleMember(id);
                tile.SetPortrait(null);
                memberTiles.Add((id, tile));
            }
        }

        // Jeden przełącznik na każdą gotową sztukę; przebudowa tylko przy zmianie zapasu.
        private void EnsureEquipment()
        {
            IReadOnlyList<EquipmentItem> items = state.Equipment.All;
            equipment.RemoveAll(id => state.Equipment.Find(id) == null);
            if (SameItems(items))
                return;
            foreach ((int _, Button button) in equipmentButtons)
                Destroy(button.gameObject);
            equipmentButtons.Clear();
            foreach (EquipmentItem item in items)
            {
                Button button = Instantiate(equipmentPrefab, equipmentContainer);
                int id = item.Id;
                button.onClick.AddListener(() => ToggleEquipment(id));
                equipmentButtons.Add((id, button));
            }
        }

        private bool SameItems(IReadOnlyList<EquipmentItem> items)
        {
            if (items.Count != equipmentButtons.Count)
                return false;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id != equipmentButtons[i].itemId)
                    return false;
            }
            return true;
        }

        private void RefreshEquipment()
        {
            foreach ((int itemId, Button button) in equipmentButtons)
            {
                EquipmentItem item = state.Equipment.Find(itemId);
                string uses = item.UsesLeft > EquipmentItem.BaseUses ? $" x{item.UsesLeft}" : "";
                SetLabel(button, $"<b>{UiWorkshopText.ItemName(item)}</b>{uses}", equipment.Contains(itemId));
                button.interactable = state.Phase == Phase.Evening;
                TooltipTrigger tooltip = button.GetComponent<TooltipTrigger>();
                if (tooltip != null)
                    tooltip.Text = UiWorkshopText.ItemTooltip(state, item);
            }
            int used = EquipmentRules.CrewSlots(EquipmentRules.Items(state, equipment));
            equipmentTitle.text = UiStyle.Caption("Przedmioty") + "  " + UiStyle.Secondary(equipmentButtons.Count == 0
                ? "brak: robi sie je w Warsztacie"
                : $"(zajete miejsca {used} z {Crew().Count}: jedno na osobe)");
        }

        private void ToggleEquipment(int itemId)
        {
            if (!equipment.Remove(itemId))
                equipment.Add(itemId);
            Refresh();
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
            summaryCaption.text = UiStyle.Caption("Ocena wyprawy");
            RefreshEquipment();
            ExpeditionPlan plan = selected.HasValue ? new ExpeditionPlan(mission, selected.Value, Crew(), reserve, equipment) : null;
            ExpeditionEstimate estimate = plan != null ? ExpeditionRules.Estimate(state, plan) : null;
            int departure = state.CurrentDay + 1;
            int lastDay = estimate != null ? departure + estimate.Days - 1 : departure;

            RefreshMembers(departure, lastDay);
            SetLabel(reserveButton, $"Zapas na dodatkowy dzien: {(reserve ? "tak" : "nie")}", reserve);
            reserveButton.interactable = state.Phase == Phase.Evening;
            SetSendButton(IsEscape ? "Wyruszamy cala osada" : "Wyslij wyprawe", estimate != null && estimate.CanSend);

            membersTitle.text = IsEscape
                ? UiStyle.Caption("Ekipa: cala osada") + "  " + UiStyle.Secondary($"({state.Residents.Count})")
                : UiStyle.Caption($"Ekipa {members.Count}/{state.Config.MaxCrewSize}")
                    + "  " + UiStyle.Secondary($"(co najmniej {state.Config.MinCrewSize})");

            if (plan == null)
            {
                targetText.text = UiStyle.Key("Wybierz cel") + "\n"
                    + UiStyle.Secondary("Kliknij sektor na mapie: ? mozna zmapowac, znany mozna przeszukac.");
                mappingButton.interactable = gatheringButton.interactable = false;
                SetLabel(mappingButton, "Mapowanie", false);
                SetLabel(gatheringButton, "Zbieranie", false);
                summaryText.text = "";
                reasonText.text = UiStyle.Secondary(state.Phase == Phase.Evening
                    ? "Wybierz cel na mapie, zeby wyslac wyprawe."
                    : UiExpeditionText.BlockReasonText(state, ExpeditionBlockReason.NotEveningPhase));
                return;
            }

            Sector target = labyrinth.Get(plan.Target);
            targetText.text = UiExpeditionText.TargetHeader(state, target);
            mappingButton.interactable = !target.IsKnown;
            gatheringButton.interactable = target.IsKnown && target.LootRemaining > 0;
            SetLabel(mappingButton, IsEscape ? "Ucieczka" : "Mapowanie", mission == MissionType.Mapping || IsEscape);
            SetLabel(gatheringButton, "Zbieranie", mission == MissionType.Gathering);
            if (IsEscape)
                mappingButton.interactable = false;

            bool routeKnown = estimate.BlockReason != ExpeditionBlockReason.TargetUnreachable
                && estimate.BlockReason != ExpeditionBlockReason.UnknownTarget
                && estimate.BlockReason != ExpeditionBlockReason.TargetIsBase;
            summaryText.text = routeKnown ? UiExpeditionText.Estimate(state, plan, estimate) : "";
            reasonText.text = estimate.CanSend
                ? ""
                : UiText.Colored(UiColors.WarningHex, UiExpeditionText.BlockReasonText(state, estimate.BlockReason));
        }

        private void ShowActive(Expedition active)
        {
            SetPlanningControlsVisible(false);
            targetText.text = UiExpeditionText.TargetHeader(state, state.Labyrinth.Get(active.Target));
            string history = UiExpeditionText.History(state, active);
            string historyBlock = history.Length > 0 ? $"\n\n<size={UiStyle.SecondarySize}>{history}</size>" : "";

            // Decyzja czeka w osobnym oknie; tu tylko przypomnienie.
            bool pending = ExpeditionEventRules.PendingDecision(state) == active && state.Phase != Phase.Evening;
            summaryCaption.text = UiStyle.Caption("Wyprawa");
            summaryText.text = UiExpeditionText.ActiveExpedition(state, active) + historyBlock;
            bool canCancel = state.Phase == Phase.Evening && CancelExpeditionCommand.CanCancel(state, active);
            reasonText.text = UiStyle.Secondary(pending
                ? "Ekipa czeka na rozkaz: decyzja jest w oknie zdarzenia (karta wyprawy po prawej)."
                : canCancel
                    ? "Odwolanie oddaje zapasy i wyposazenie do magazynu."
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
            foreach ((int residentId, CrewTileView tile) in memberTiles)
            {
                Resident resident = AssignmentRules.FindResident(state, residentId);
                bool chosen = IsEscape || members.Contains(residentId);
                bool canJoin = ExpeditionRules.CanJoin(state, residentId, departure, lastDay);
                tile.Show(resident.Name, MemberDetail(state, resident, canJoin), chosen, evening && !IsEscape && (chosen || canJoin),
                    UiTooltips.Resident(state, resident));
            }
        }

        // Pod imieniem na kafelku: cechy, stres i statusy; na wygaszonym kafelku zamiast cech powód, dla którego osoba nie może iść.
        private static string MemberDetail(GameState state, Resident resident, bool canJoin)
        {
            var parts = new List<string>();
            // Kafelek mieści imię i dwie krótkie linie, więc powód to samo słowo (szczegóły w podpowiedzi).
            if (canJoin)
            {
                foreach (TraitDefinition trait in resident.Traits)
                    parts.Add(UiStyle.Secondary(trait.Name));
            }
            var statuses = new List<string> { UiText.StressCompact(state.Config, resident.Stress) };
            foreach (ResidentStatus status in resident.Statuses)
                statuses.Add(UiText.StatusCompact(status));
            parts.Add($"<size={UiStyle.SecondarySize}>{string.Join(" ", statuses)}</size>");
            if (!canJoin)
            {
                parts.Add(UiStyle.Secondary(UiExpeditionText.UnavailableReason(state, resident)));
            }
            return string.Join("\n", parts);
        }

        private static void SetLabel(Button button, string text, bool on)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
            if (button.targetGraphic != null)
                button.targetGraphic.color = on ? UiColors.ToggleOn : UiColors.ToggleOff;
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

        private void RestorePlan(ExpeditionPlan plan)
        {
            selected = plan.Target;
            mission = plan.Mission;
            members.Clear();
            // Skład ucieczki wynika z misji, więc nie zostaje jako wybór do zwykłej wyprawy.
            if (plan.Mission != MissionType.Escape)
                members.AddRange(plan.MemberIds);
            reserve = plan.ExtraSupplyDay;
            equipment.Clear();
            equipment.AddRange(plan.ItemIds);
        }

        // Ucieczka jest możliwa tylko przy zaznaczonym Wyjściu.
        private bool IsEscape
        {
            get { return selected.HasValue && mission == MissionType.Escape; }
        }

        // Ucieka cała osada; na inne misje idą osoby wybrane na kafelkach.
        private List<int> Crew()
        {
            return IsEscape ? EscapeRules.Crew(state) : members;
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
                {
                    // Po odwołaniu plan wraca do panelu: gracz poprawia cel, ekipę lub zapas i wysyła ponownie.
                    RestorePlan(active.ToPlan());
                    CancelRequested?.Invoke(active.Id);
                }
                return;
            }
            if (!selected.HasValue)
                return;

            var plan = new ExpeditionPlan(mission, selected.Value, Crew(), reserve, equipment);
            if (!ExpeditionRules.Estimate(state, plan).CanSend)
                return;
            members.Clear();
            equipment.Clear();
            reserve = false;
            selected = null;
            PlanRequested?.Invoke(plan);
        }
    }
}
