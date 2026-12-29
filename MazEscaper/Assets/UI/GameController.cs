using System.Collections.Generic;
using UnityEngine;
using Core;
using Data;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;
using Exception = System.Exception;

namespace UI
{
    public class GameController : MonoBehaviour
    {
        [SerializeField] private GameConfigAsset configAsset;
        [SerializeField] private GameContentAsset contentAsset;
        [SerializeField] private int fixedSeed = 0;
        [SerializeField] private List<GameView> views = new List<GameView>();
        [SerializeField] private SettlerListView settlerListView;
        [SerializeField] private List<PlacesView> placesViews = new List<PlacesView>();
        [SerializeField] private PortionBarView portionBarView;
        [SerializeField] private Button undoButton;
        [SerializeField] private ExpeditionDraft expeditionDraft;
        [SerializeField] private ExpeditionPlanView expeditionPlanView;
        [SerializeField] private ExpeditionRoadView expeditionRoadView;
        [SerializeField] private ExpeditionPinsView expeditionPinsView;
        [SerializeField] private ExpeditionDecisionView expeditionDecisionView;
        [SerializeField] private WorkshopView workshopView;
        [Tooltip("Próba: Warsztat jako stół, otwierany kliknięciem budynku. Puste: budynek otwiera zwykłe okno.")]
        [SerializeField] private WorkshopTableView workshopTableView;
        [SerializeField] private LabyrinthMapWindow labyrinthMapWindow;
        [SerializeField] private WindowGroup windowGroup;
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private LabyrinthSelection labyrinthSelection;
        [SerializeField] private LabyrinthSearchView labyrinthSearchView;
        [SerializeField] private ZoneCardView zoneCardView;
        [Tooltip("Karta strefy w oknie mapy 2D.")]
        [SerializeField] private ZoneCardView mapZoneCardView;
        [SerializeField] private EveningReportWindow eveningReportWindow;
        [SerializeField] private BuildingWindowView buildingWindow;
        [SerializeField] private StorageView storageView;
        [SerializeField] private SettlementUpgradesView settlementUpgradesView;
        [SerializeField] private EndingView endingView;
        [SerializeField] private JournalView journalView;
        [SerializeField] private DiaryPageView diaryPageView;
        [SerializeField] private SettlerView settlerView;
        [SerializeField] private StartScreenView startScreenView;
        [SerializeField] private MainMenuView mainMenu;
        [SerializeField] private PauseView pauseView;
        [SerializeField] private ConfirmDialogView confirmDialog;
        [Tooltip("Autozapis po każdym ruchu gracza; wczytanie przy starcie.")]
        [SerializeField] private bool useSave = true;

        private CommandHistory commandHistory;
        private GameState state;
        private ISaveStore saveStore;

        private void Start()
        {
            commandHistory = new CommandHistory();
            saveStore = new JsonFileSaveStore();
            GameContent content = contentAsset.ToContent();
            state = (useSave ? TryLoad(content) : null) ?? NewGame(content);
            mainMenu.SetOpen(!GameLaunch.TakeSkipMenu());
            RenderViews();
            
            foreach (PlacesView places in placesViews)
            {
                places.DieDropped += OnDieMoveRequested;
                places.TakeBackRequested += OnDieTakeBackRequested;
                places.PlaceClicked += OnPlaceClicked;
            }
            settlerListView.PersonClicked += settlerView.Toggle;
            settlerView.PersonShown += settlerListView.Select;
            buildingWindow.PlaceShown += OnPlaceShown;
            buildingWindow.DieDropped += OnDieMoveRequested;
            buildingWindow.TakeBackRequested += OnDieTakeBackRequested;
            storageView.WorkshopRequested += OnWorkshopRequested;
            settlerListView.TakeBackRequested += OnDieTakeBackRequested;
            settlerListView.RerollRequested += OnRerollRequested;
            settlerListView.RationToggled += OnRationToggled;
            workshopView.OrderRequested += OnWorkshopOrderRequested;
            workshopView.SectorRequested += OnSectorRequested;
            if (workshopTableView != null)
            {
                workshopTableView.OrderRequested += OnWorkshopOrderRequested;
                workshopTableView.OtherWorkRequested += workshopView.Open;
            }
            portionBarView.PortionChosen += OnPortionChosen;
            settlementUpgradesView.BuildRequested += OnBuildRequested;
            settlementUpgradesView.CancelRequested += OnBuildCancelRequested;
            undoButton.onClick.AddListener(OnUndoButtonClicked);
            expeditionPlanView.PlanRequested += OnPlanExpeditionRequested;
            expeditionRoadView.CancelRequested += OnCancelExpeditionRequested;
            expeditionRoadView.DecisionRequested += expeditionDecisionView.Open;
            expeditionPinsView.CrewRequested += OnCrewRequested;
            labyrinthSearchView.MapRequested += labyrinthMapWindow.Open;
            zoneCardView.PlanRequested += expeditionDraft.Open;
            mapZoneCardView.PlanRequested += OnPlanFromMapRequested;
            eveningReportWindow.PlanRequested += ShowLabyrinth;
            expeditionDecisionView.OptionChosen += OnExpeditionOptionChosen;
            expeditionDecisionView.RerollRequested += OnPoolRerollRequested;
            endingView.NewGameRequested += OnNewGameRequested;
            startScreenView.KitChosen += OnStartingKitChosen;
            mainMenu.ContinueRequested += OnContinueRequested;
            mainMenu.NewGameRequested += OnNewGameFromMenuRequested;
            pauseView.MenuRequested += OnMenuRequested;
            journalView.MapRequested += ShowLabyrinth;
            journalView.PageRequested += diaryPageView.Open;
            diaryPageView.MapRequested += ShowLabyrinth;
            diaryPageView.Read += OnPageRead;
        }

        private GameState NewGame(GameContent content)
        {
            int seed = fixedSeed != 0 ? fixedSeed : Random.Range(1, int.MaxValue);
            new UnityLogSink().Log($"Seed: {seed}");
            return new GameState(configAsset.ToConfig(), new SeededRandom(seed), content);
        }

        // Zapis z innej wersji gry albo uszkodzony: ostrzeżenie i nowa gra zamiast błędu na starcie.
        private GameState TryLoad(GameContent content)
        {
            if (!saveStore.HasSave)
                return null;
            try
            {
                GameState loaded = SaveMapper.ToState(saveStore.Load(), content);
                Debug.Log($"Wczytano zapis: dzień {loaded.CurrentDay}.");
                return loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Nie udało się wczytać zapisu ({exception.Message}). Nowa gra.");
                return null;
            }
        }

        // GDD 10.4: autozapis; po końcu gry zapis znika (nie ma czego kontynuować). Gra bez wybranego kompletu jeszcze się nie zaczęła.
        private void AutoSave()
        {
            if (!useSave || state.StartingKits.Count > 0)
                return;
            if (state.IsOver)
                saveStore.Delete();
            else
                saveStore.Save(SaveMapper.ToData(state));
        }

        private void OnNewGameRequested()
        {
            saveStore.Delete();
            GameLaunch.SkipMenuOnce();
            ReloadScene();
        }

        private static void ReloadScene()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnContinueRequested()
        {
            mainMenu.SetOpen(false);
            RenderViews();
        }

        // Trwająca gra przepada, więc najpierw pytanie. Bez niej pod menu czeka już nowa.
        private void OnNewGameFromMenuRequested()
        {
            if (GameplayUi.IsRunning(state))
                confirmDialog.Ask("Zacząć nową grę?", $"Obecna gra z dnia {state.CurrentDay} zniknie.", "Zacznij nową", OnNewGameRequested);
            else
                OnContinueRequested();
        }

        // Po końcu gry menu dostaje od razu świeżą.
        private void OnMenuRequested()
        {
            if (state.IsOver)
            {
                ReloadScene();
                return;
            }
            windowGroup.CloseCurrent();
            mainMenu.SetOpen(true);
            RenderViews();
        }

        // Po każdej zmianie stanu gry: zapis i odświeżenie widoków.
        private void AfterMove()
        {
            AutoSave();
            RenderViews();
        }

        void OnDestroy()
        {
            foreach (PlacesView places in placesViews)
            {
                places.DieDropped -= OnDieMoveRequested;
                places.TakeBackRequested -= OnDieTakeBackRequested;
                places.PlaceClicked -= OnPlaceClicked;
            }
            settlerListView.PersonClicked -= settlerView.Toggle;
            settlerView.PersonShown -= settlerListView.Select;
            buildingWindow.PlaceShown -= OnPlaceShown;
            buildingWindow.DieDropped -= OnDieMoveRequested;
            buildingWindow.TakeBackRequested -= OnDieTakeBackRequested;
            storageView.WorkshopRequested -= OnWorkshopRequested;
            settlerListView.TakeBackRequested -= OnDieTakeBackRequested;
            settlerListView.RerollRequested -= OnRerollRequested;
            settlerListView.RationToggled -= OnRationToggled;
            workshopView.OrderRequested -= OnWorkshopOrderRequested;
            workshopView.SectorRequested -= OnSectorRequested;
            if (workshopTableView != null)
            {
                workshopTableView.OrderRequested -= OnWorkshopOrderRequested;
                workshopTableView.OtherWorkRequested -= workshopView.Open;
            }
            portionBarView.PortionChosen -= OnPortionChosen;
            settlementUpgradesView.BuildRequested -= OnBuildRequested;
            settlementUpgradesView.CancelRequested -= OnBuildCancelRequested;
            expeditionPlanView.PlanRequested -= OnPlanExpeditionRequested;
            expeditionRoadView.CancelRequested -= OnCancelExpeditionRequested;
            expeditionRoadView.DecisionRequested -= expeditionDecisionView.Open;
            expeditionPinsView.CrewRequested -= OnCrewRequested;
            labyrinthSearchView.MapRequested -= labyrinthMapWindow.Open;
            zoneCardView.PlanRequested -= expeditionDraft.Open;
            mapZoneCardView.PlanRequested -= OnPlanFromMapRequested;
            eveningReportWindow.PlanRequested -= ShowLabyrinth;
            expeditionDecisionView.OptionChosen -= OnExpeditionOptionChosen;
            expeditionDecisionView.RerollRequested -= OnPoolRerollRequested;
            endingView.NewGameRequested -= OnNewGameRequested;
            startScreenView.KitChosen -= OnStartingKitChosen;
            mainMenu.ContinueRequested -= OnContinueRequested;
            mainMenu.NewGameRequested -= OnNewGameFromMenuRequested;
            pauseView.MenuRequested -= OnMenuRequested;
            journalView.MapRequested -= ShowLabyrinth;
            journalView.PageRequested -= diaryPageView.Open;
            diaryPageView.MapRequested -= ShowLabyrinth;
            diaryPageView.Read -= OnPageRead;
        }

        private void RenderViews()
        {
            foreach (GameView view in views)
                view.Render(state);
            undoButton.interactable = commandHistory.CanUndo(state);
        }

        // Przycisk fazy: gdy ekipa czeka na decyzję, otwiera ją; gdy zalecane czynności nie są zrobione (PhaseReadiness), najpierw "Na pewno?".
        public void OnNextPhaseClicked()
        {
            if (PhaseRules.BlockReason(state) == PhaseBlockReason.ExpeditionDecisionPending)
                expeditionDecisionView.Open();
            if (!PhaseRules.CanAdvance(state))
                return;
            List<PhaseTodo> todos = PhaseReadiness.Pending(state);
            if (todos.Count == 0 || confirmDialog == null)
            {
                AdvancePhase();
                return;
            }
            var reasons = new List<string>();
            foreach (PhaseTodo todo in todos)
                reasons.Add(UiText.TodoText(state, todo));
            confirmDialog.Ask(UiText.NextPhaseAction(state.Phase) + "?", string.Join("\n", reasons),
                UiText.NextPhaseAction(state.Phase), AdvancePhase);
        }

        private void AdvancePhase()
        {
            if (!PhaseRules.CanAdvance(state))
                return;
            var advancePhaseCommand = new AdvancePhaseCommand();
            advancePhaseCommand.Execute(state);
            commandHistory.Clear();
            AfterMove();
        }

        private void OnPlaceClicked(PlaceBadgeView place)
        {
            switch (place.Badge.Action)
            {
                case PlaceAction.Building:
                    buildingWindow.Toggle(place.Badge.PlaceId, (RectTransform)place.transform);
                    break;
                case PlaceAction.Workshop:
                    if (workshopTableView != null)
                        workshopTableView.Open();
                    else
                        workshopView.Open();
                    break;
                case PlaceAction.Upgrades:
                    settlementUpgradesView.Open();
                    break;
                case PlaceAction.Labyrinth:
                    ShowLabyrinth();
                    break;
                case PlaceAction.Decision:
                    expeditionDecisionView.Open();
                    break;
            }
        }

        private void OnPlaceShown(string placeId)
        {
            foreach (PlacesView places in placesViews)
                places.Select(placeId);
        }

        // Z Magazynu: strona klikniętej części albo sam Warsztat.
        private void OnWorkshopRequested(string partId)
        {
            if (partId != null)
                workshopView.OpenPart(partId);
            else
                workshopView.Open();
        }

        private void OnDieTakeBackRequested(int residentId, int dieIndex)
        {
            OnDieMoveRequested(residentId, dieIndex, null);
        }

        // Upuszczenie kości: na cel (położenie albo przeniesienie z innego celu) albo do wolnych (cel null = zdjęcie).
        // Upuszczenie niedozwolone nic nie zmienia: kość wraca na swoje miejsce.
        private void OnDieMoveRequested(int residentId, int dieIndex, string targetId)
        {
            bool assigned = state.Assignments.IsAssigned(residentId, dieIndex);
            if (targetId == null)
            {
                if (AssignmentRules.CanRemove(state, residentId, dieIndex))
                    Execute(new UnassignDieCommand(residentId, dieIndex));
            }
            else if (assigned)
            {
                if (AssignmentRules.CanMove(state, residentId, dieIndex, targetId))
                    Execute(new MoveDieCommand(residentId, dieIndex, targetId));
            }
            else if (AssignmentRules.CanAssign(state, residentId, dieIndex, targetId))
            {
                Execute(new AssignDieCommand(residentId, dieIndex, targetId));
            }
            AfterMove();
        }

        // Przerzutu nie da się cofnąć; historia znika, bo cofnięcie wcześniejszego zdjęcia kości położyłoby ją
        // z nową wartością tam, gdzie ta wartość by nie przeszła (np. Opieka 4+).
        private void OnRerollRequested(int residentId, int dieIndex)
        {
            if (!DiceRules.CanReroll(state, residentId, dieIndex))
                return;
            new RerollDieCommand(residentId, dieIndex).Execute(state);
            commandHistory.Clear();
            AfterMove();
        }

        private void Execute(IUndoableCommand command)
        {
            command.Execute(state);
            commandHistory.Add(command);
            AfterMove();
        }

        // Wybór, który zmienia się kolejnym wyborem, więc nie trafia pod przycisk Cofnij.
        private void Choose(ICommand command)
        {
            command.Execute(state);
            AfterMove();
        }

        private void OnWorkshopOrderRequested(WorkshopOrder order, int crafterId)
        {
            if (WorkshopRules.BlockReason(state, order) == WorkshopBlockReason.None
                && WorkshopRules.CrafterBlockReason(state, order, crafterId) == AssignBlockReason.None)
                Choose(new SetWorkshopOrderCommand(order, crafterId));
        }

        private void OnSectorRequested(int sectorId)
        {
            ShowLabyrinth(sectorId);
        }

        private void ShowLabyrinth()
        {
            ShowLabyrinth(null);
        }

        // Z Dziennika i Warsztatu: przelot nad labirynt. null: bez zmiany wybranej strefy.
        private void ShowLabyrinth(int? sectorId)
        {
            windowGroup.CloseCurrent();
            worldCamera.Show(WorldPlace.Labyrinth);
            if (sectorId.HasValue)
                labyrinthSelection.Select(sectorId);
        }

        private void OnPlanFromMapRequested()
        {
            windowGroup.CloseCurrent();
            expeditionDraft.Open();
        }

        // Tabliczka ekipy nad labiryntem: z bliska, a gdy ekipa czeka na decyzję, od razu z oknem.
        private void OnCrewRequested()
        {
            worldCamera.Show(WorldPlace.Crew);
            expeditionDecisionView.Open();
        }

        private void OnPageRead(Landmark landmark)
        {
            new ReadPageCommand(landmark).Execute(state);
            AfterMove();
        }

        // Decyzja otwierająca grę: bez cofania.
        private void OnStartingKitChosen(string equipmentId)
        {
            if (!state.StartingKits.Contains(equipmentId))
                return;
            new ChooseStartingKitCommand(equipmentId).Execute(state);
            AfterMove();
        }

        private void OnBuildRequested(string upgradeId)
        {
            if (SettlementUpgradeRules.BlockReason(state, upgradeId) == ConstructionBlockReason.None)
                Choose(new StartConstructionCommand(upgradeId));
        }

        private void OnBuildCancelRequested()
        {
            if (SettlementUpgradeRules.CanCancel(state))
                Choose(new CancelConstructionCommand());
        }

        private void OnPortionChosen(FoodPortion portion)
        {
            if (PortionRules.CanChoose(state, portion))
                Choose(new SetPortionCommand(portion));
        }

        private void OnRationToggled(int residentId)
        {
            Choose(new ToggleRationCommand(residentId));
        }

        private void OnPlanExpeditionRequested(ExpeditionPlan plan)
        {
            var command = new PlanExpeditionCommand(plan);
            command.Execute(state);
            commandHistory.Add(command);
            AfterMove();
        }

        // Po odwołaniu plan wraca do panelu: gracz poprawia cel, ekipę lub zapas i wysyła ponownie.
        private void OnCancelExpeditionRequested(Expedition expedition)
        {
            var command = new CancelExpeditionCommand(expedition.Id);
            command.Execute(state);
            commandHistory.Add(command);
            AfterMove();
            expeditionDraft.Restore(expedition);
        }

        // Decyzja w labiryncie nie trafia do historii: skutek może losować (kto ranny), cofnięcie pozwalałoby losować do skutku.
        private void OnExpeditionOptionChosen(int expeditionId, string optionId, IReadOnlyList<int> dice, int? memberId)
        {
            new ResolveExpeditionEventCommand(expeditionId, optionId, dice, memberId).Execute(state);
            AfterMove();
        }

        private void OnPoolRerollRequested(int expeditionId, int dieIndex)
        {
            new RerollPoolDieCommand(expeditionId, dieIndex).Execute(state);
            AfterMove();
        }

        private void OnUndoButtonClicked()
        {
            if (commandHistory.CanUndo(state))
                commandHistory.Remove(state);
            AfterMove();
        }
    }
}