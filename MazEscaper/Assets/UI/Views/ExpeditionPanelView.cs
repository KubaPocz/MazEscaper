using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Labiryntu (GDD 3, 10.1): zakładki szukanego celu, wskazówki o nim, mapa z wyborem strefy, a obok panel tej strefy: liczby planu, ekipa, wyposażenie,
    /// zapas na dodatkowy dzień, ocena i przycisk. Misja wynika ze strefy (nieznana: mapowanie, znana: zbieranie, otwarte Wyjście: ucieczka).
    /// Gdy wyprawa już jest: jej stan i odwołanie przed wymarszem.
    /// Szkic planu (cel, ekipa, wyposażenie) to stan tego widoku, nie gry: liczy i sprawdza go Core.
    /// Decyzje w trakcie wyprawy są w osobnym oknie (ExpeditionDecisionView), nie na mapie.
    /// Zmienia: tylko własne UI. Decyzje wysyła zdarzeniami (PlanRequested, CancelRequested) do GameController.
    /// </summary>
    public class ExpeditionPanelView : GameView
    {
        // Kolejność zakładek.
        private static readonly SectorLocation[] Goals = { SectorLocation.MechanismChamber, SectorLocation.Exit };

        [SerializeField] private TabStripView goalTabs;
        [SerializeField] private HintsCardView hints;
        [SerializeField] private LabyrinthMapView map;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private InfoRowView rowPrefab;
        [SerializeField] private GameObject planningControls;
        [SerializeField] private TMP_Text membersTitle;
        [SerializeField] private RectTransform membersContainer;
        [SerializeField] private CrewTileView memberPrefab;
        [SerializeField] private TMP_Text equipmentTitle;
        [SerializeField] private RectTransform equipmentContainer;
        [SerializeField] private ItemTileView equipmentPrefab;
        [SerializeField] private Button reserveButton;
        [SerializeField] private TMP_Text assessment;
        [SerializeField] private TMP_Text reasonText;
        [SerializeField] private Button sendButton;

        public event Action<ExpeditionPlan> PlanRequested;
        public event Action<int> CancelRequested;
        public event Action DecisionRequested;

        private readonly List<InfoRowView> rows = new List<InfoRowView>();
        private readonly List<(int residentId, CrewTileView tile)> memberTiles = new List<(int, CrewTileView)>();
        private readonly List<(int itemId, ItemTileView tile)> equipmentTiles = new List<(int, ItemTileView)>();

        private GameState state;
        private int goalTab;
        private int? selected;
        private readonly List<int> members = new List<int>();
        private bool reserve;
        private readonly List<int> equipment = new List<int>();

        private void Awake()
        {
            map.SectorClicked += OnSectorClicked;
            goalTabs.Clicked += OnGoalClicked;
            reserveButton.onClick.AddListener(() => { reserve = !reserve; Refresh(); });
            sendButton.onClick.AddListener(OnSendClicked);
        }

        public override void Render(GameState gameState)
        {
            // Nowa gra albo wczytany zapis: szkic planu dotyczył innego labiryntu.
            bool newGame = state != gameState;
            state = gameState;
            if (newGame)
            {
                ClearPlan();
                goalTab = DefaultGoal();
            }
            EnsureMembers();
            EnsureEquipment();
            Refresh();
        }

        private void EnsureMembers()
        {
            if (SameIds(memberTiles, state.Residents, resident => resident.Id))
                return;
            foreach ((int _, CrewTileView tile) in memberTiles)
                Destroy(tile.gameObject);
            memberTiles.Clear();
            members.RemoveAll(id => AssignmentRules.FindResident(state, id) == null);
            foreach (Resident resident in state.Residents)
            {
                CrewTileView tile = Instantiate(memberPrefab, membersContainer);
                int id = resident.Id;
                tile.Clicked += () => Toggle(members, id);
                memberTiles.Add((id, tile));
            }
        }

        // Jeden kafelek na każdą gotową sztukę; przebudowa tylko przy zmianie zapasu.
        private void EnsureEquipment()
        {
            IReadOnlyList<EquipmentItem> items = state.Equipment.All;
            equipment.RemoveAll(id => state.Equipment.Find(id) == null);
            if (SameIds(equipmentTiles, items, item => item.Id))
                return;
            foreach ((int _, ItemTileView tile) in equipmentTiles)
                Destroy(tile.gameObject);
            equipmentTiles.Clear();
            foreach (EquipmentItem item in items)
            {
                ItemTileView tile = Instantiate(equipmentPrefab, equipmentContainer);
                int id = item.Id;
                tile.Clicked += () => Toggle(equipment, id);
                equipmentTiles.Add((id, tile));
            }
        }

        private static bool SameIds<TView, TModel>(List<(int id, TView view)> tiles, IReadOnlyList<TModel> models, Func<TModel, int> idOf)
        {
            if (tiles.Count != models.Count)
                return false;
            for (int i = 0; i < models.Count; i++)
            {
                if (tiles[i].id != idOf(models[i]))
                    return false;
            }
            return true;
        }

        private void Refresh()
        {
            Expedition active = ExpeditionRules.FindActive(state);
            goalTabs.Select(goalTab);
            hints.Show(state, Goals[goalTab]);
            map.Show(state, selected, active, Goals[goalTab]);
            Sector target = active != null ? state.Labyrinth.Get(active.Target) : SelectedSector;
            title.text = target != null ? UiExpeditionPlanText.Title(state, target) : "Wyprawa";
            subtitle.text = target != null ? UiExpeditionPlanText.Subtitle(state, target) : "Wybierz strefe na mapie.";
            planningControls.SetActive(active == null && target != null);

            if (active != null)
                ShowActive(active);
            else if (target != null)
                ShowPlan(target);
            else
                ShowNothingSelected();
        }

        private void ShowNothingSelected()
        {
            ShowRows(new List<(string, string)>());
            assessment.text = UiText.Colored(UiColors.SoftHex, "Strefe ze znakiem ? mozna zmapowac, a znana przeszukac.");
            reasonText.text = "";
            SetSendButton("Wybierz cel", false);
        }

        private void ShowPlan(Sector target)
        {
            MissionType mission = Mission;
            var plan = new ExpeditionPlan(mission, target.Id, Crew(), reserve, equipment);
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            // Bez drogi nie ma czego liczyć: zostaje sam powód.
            bool reachable = LabyrinthRules.KnownPathLength(state.Labyrinth, target.Id).HasValue;
            planningControls.SetActive(reachable);
            ShowRows(reachable ? UiExpeditionPlanText.Rows(state, plan, estimate) : new List<(string, string)>());
            assessment.text = reachable && estimate.CanSend ? UiExpeditionPlanText.Assessment(state, plan, estimate) : "";
            reasonText.text = estimate.CanSend
                ? "" : UiText.Colored(UiColors.WarningHex, UiExpeditionText.BlockReasonText(state, estimate.BlockReason));
            SetSendButton(UiExpeditionPlanText.SendLabel(state, plan), estimate.CanSend);

            int departure = state.CurrentDay + 1;
            RefreshMembers(departure, departure + Math.Max(1, estimate.Days) - 1);
            RefreshEquipment(target);
            SetToggle(reserveButton, $"Zapas na dodatkowy dzien: {(reserve ? "tak" : "nie")}", reserve);
            reserveButton.interactable = state.Phase == Phase.Evening;
        }

        private void ShowActive(Expedition active)
        {
            ShowRows(UiExpeditionText.ActiveRows(state, active));
            assessment.text = UiExpeditionText.History(state, active);

            bool pending = ExpeditionEventRules.PendingDecision(state) == active && state.Phase != Phase.Evening;
            bool canCancel = state.Phase == Phase.Evening && CancelExpeditionCommand.CanCancel(state, active);
            reasonText.text = pending ? UiText.Colored(UiColors.WarningHex, "Ekipa czeka na decyzje.")
                : UiStyle.Secondary(canCancel ? "Odwolanie oddaje zapasy i wyposazenie do magazynu." : "Kolejna wyprawa po powrocie ekipy.");
            SetSendButton(pending ? "Decyzja w labiryncie" : canCancel ? "Odwolaj wyprawe" : "Wyprawa w toku", pending || canCancel);
        }

        private void ShowRows(List<(string caption, string value)> values)
        {
            rowsContainer.gameObject.SetActive(values.Count > 0);
            while (rows.Count < values.Count)
                rows.Add(Instantiate(rowPrefab, rowsContainer));
            for (int i = 0; i < rows.Count; i++)
            {
                if (i < values.Count)
                    rows[i].Show(values[i].caption, values[i].value);
                else
                    rows[i].Hide();
            }
        }

        private void RefreshMembers(int departure, int lastDay)
        {
            membersTitle.text = Heading("Ekipa", IsEscape
                ? $"cala osada ({state.Residents.Count})"
                : $"{members.Count} z {state.Config.MaxCrewSize}, co najmniej {state.Config.MinCrewSize}");
            bool evening = state.Phase == Phase.Evening;
            foreach ((int residentId, CrewTileView tile) in memberTiles)
            {
                Resident resident = AssignmentRules.FindResident(state, residentId);
                bool chosen = IsEscape || members.Contains(residentId);
                bool canJoin = ExpeditionRules.CanJoin(state, residentId, departure, lastDay);
                tile.Show(UiPortraits.Of(state, residentId), resident.Name, MemberDetail(state, resident, canJoin), chosen, evening && !IsEscape && (chosen || canJoin),
                    UiTooltips.Resident(state, resident));
            }
        }

        private void RefreshEquipment(Sector target)
        {
            int used = EquipmentRules.CrewSlots(EquipmentRules.Items(state, equipment));
            equipmentTitle.text = Heading("Wyposazenie", equipmentTiles.Count == 0
                ? "brak: robi sie je w Warsztacie" : $"miejsca {used} z {Crew().Count}, jedno na osobe");
            foreach ((int itemId, ItemTileView tile) in equipmentTiles)
            {
                EquipmentItem item = state.Equipment.Find(itemId);
                tile.Show(item.Definition.Id, UiWorkshopText.ItemName(item), UiExpeditionPlanText.ItemDetail(state, item, target), equipment.Contains(itemId),
                    state.Phase == Phase.Evening, UiWorkshopText.ItemTooltip(state, item));
            }
        }

        // Pod imieniem na kafelku: cecha labiryntowa (cecha pracy na wyprawie nic nie daje) i stres ze statusami; gdy osoba nie może iść, zamiast cechy powód.
        private static string MemberDetail(GameState state, Resident resident, bool canJoin)
        {
            var lines = new List<string>
            {
                canJoin ? resident.TraitOf(TraitKind.Labyrinth)?.Name ?? ""
                    : UiExpeditionText.UnavailableReason(state, resident)
            };
            var statuses = new List<string> { UiText.StressCompact(state.Config, resident.Stress) };
            foreach (ResidentStatus status in resident.Statuses)
                statuses.Add(UiText.StatusCompact(status));
            lines.Add(string.Join(" ", statuses));
            return string.Join("\n", lines);
        }

        private static string Heading(string text, string note)
        {
            return $"<b>{text}</b>  {UiStyle.Secondary(note)}";
        }

        private static void SetToggle(Button button, string text, bool on)
        {
            button.GetComponentInChildren<TMP_Text>(true).text = text;
            button.targetGraphic.color = on ? UiColors.ToggleOn : UiColors.ToggleOff;
        }

        private void SetSendButton(string text, bool interactable)
        {
            sendButton.GetComponentInChildren<TMP_Text>(true).text = text;
            sendButton.interactable = interactable;
        }

        // Zaznaczenie strefy z innego okna (Warsztat: skąd wziąć część).
        public void ShowSector(int sectorId)
        {
            selected = sectorId;
            Refresh();
        }

        private void OnGoalClicked(int tab)
        {
            goalTab = tab;
            Refresh();
        }

        // Po znalezieniu Komory szuka się już tylko Wyjścia.
        private int DefaultGoal()
        {
            List<Sector> searched = ClueRules.SearchedGoals(state);
            return searched.Count == 1 ? Array.IndexOf(Goals, searched[0].Location) : 0;
        }

        private void OnSectorClicked(int sectorId)
        {
            selected = sectorId == Sector.BaseId || sectorId == selected ? (int?)null : sectorId;
            Refresh();
        }

        private void Toggle(List<int> chosen, int id)
        {
            if (!chosen.Remove(id))
                chosen.Add(id);
            Refresh();
        }

        private Sector SelectedSector
        {
            get { return selected.HasValue ? state.Labyrinth.Get(selected.Value) : null; }
        }

        private MissionType Mission
        {
            get { return ExpeditionRules.DefaultMission(state, SelectedSector); }
        }

        private bool IsEscape
        {
            get { return selected.HasValue && Mission == MissionType.Escape; }
        }

        // Ucieka cała osada; na inne misje idą osoby wybrane na kafelkach.
        private List<int> Crew()
        {
            return IsEscape ? EscapeRules.Crew(state) : members;
        }

        private void ClearPlan()
        {
            selected = null;
            members.Clear();
            equipment.Clear();
            reserve = false;
        }

        private void RestorePlan(ExpeditionPlan plan)
        {
            ClearPlan();
            selected = plan.Target;
            // Skład ucieczki wynika z misji, więc nie zostaje jako wybór do zwykłej wyprawy.
            if (plan.Mission != MissionType.Escape)
                members.AddRange(plan.MemberIds);
            reserve = plan.ExtraSupplyDay;
            equipment.AddRange(plan.ItemIds);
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
                else if (ExpeditionEventRules.PendingDecision(state) == active && state.Phase != Phase.Evening)
                {
                    DecisionRequested?.Invoke();
                }
                return;
            }
            if (!selected.HasValue)
                return;
            var plan = new ExpeditionPlan(Mission, selected.Value, Crew(), reserve, equipment);
            if (!ExpeditionRules.Estimate(state, plan).CanSend)
                return;
            ClearPlan();
            PlanRequested?.Invoke(plan);
        }
    }
}
