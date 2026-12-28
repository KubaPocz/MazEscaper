using System.Collections.Generic;
using UnityEngine;
using Core;
using Data;
using UnityEngine.SceneManagement;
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
        [SerializeField] private AssignmentPanelView assignmentPanelView;
        [SerializeField] private SettlerListView settlerListView;
        [SerializeField] private SettlementDayView settlementDayView;
        [SerializeField] private ExpeditionPanelView expeditionPanelView;
        [SerializeField] private ExpeditionDecisionView expeditionDecisionView;
        [SerializeField] private WorkshopView workshopView;
        [SerializeField] private CenterTabsView centerTabs;
        [SerializeField] private SettlementUpgradesView settlementUpgradesView;
        [SerializeField] private EndingView endingView;
        [SerializeField] private JournalView journalView;
        [SerializeField] private DiaryPageView diaryPageView;
        [SerializeField] private SettlerView settlerView;
        [SerializeField] private StartScreenView startScreenView;
        [SerializeField] private ConfirmDialogView confirmDialog;
        [Tooltip("Autozapis na poczatku dnia, po raporcie i po decyzji w labiryncie; wczytanie przy starcie.")]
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
            RenderViews();
            
            assignmentPanelView.AssignRequested += OnAssignRequested;
            assignmentPanelView.DieMoveRequested += OnDieMoveRequested;
            assignmentPanelView.RerollRequested += OnRerollRequested;
            assignmentPanelView.RationToggled += OnRationToggled;
            settlerListView.PersonClicked += settlerView.Open;
            settlerListView.TakeBackRequested += OnDieTakeBackRequested;
            settlerListView.RerollRequested += OnRerollRequested;
            settlerListView.RationToggled += OnRationToggled;
            assignmentPanelView.WorkshopRequested += workshopView.Open;
            workshopView.OrderRequested += OnWorkshopOrderRequested;
            workshopView.SectorRequested += OnSectorRequested;
            settlementDayView.PortionChosen += OnPortionChosen;
            settlementUpgradesView.BuildRequested += OnBuildRequested;
            settlementUpgradesView.CancelRequested += OnBuildCancelRequested;
            assignmentPanelView.undoButton.onClick.AddListener(OnUndoButtonClicked);
            expeditionPanelView.PlanRequested += OnPlanExpeditionRequested;
            expeditionPanelView.CancelRequested += OnCancelExpeditionRequested;
            expeditionDecisionView.OptionChosen += OnExpeditionOptionChosen;
            expeditionDecisionView.RerollRequested += OnPoolRerollRequested;
            endingView.NewGameRequested += OnNewGameRequested;
            startScreenView.KitChosen += OnStartingKitChosen;
            assignmentPanelView.PersonClicked += settlerView.Open;
            journalView.MapRequested += OnMapRequested;
            journalView.PageRequested += diaryPageView.Open;
            diaryPageView.MapRequested += OnMapRequested;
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
                Debug.Log($"Wczytano zapis: dzien {loaded.CurrentDay}.");
                return loaded;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Nie udalo sie wczytac zapisu ({exception.Message}). Nowa gra.");
                return null;
            }
        }

        // GDD 10.4: autozapis; po końcu gry zapis znika (nie ma czego kontynuować).
        private void AutoSave()
        {
            if (!useSave)
                return;
            if (state.IsOver)
                saveStore.Delete();
            else
                saveStore.Save(SaveMapper.ToData(state));
        }

        private void OnNewGameRequested()
        {
            saveStore.Delete();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnDestroy()
        {
            assignmentPanelView.AssignRequested -= OnAssignRequested;
            assignmentPanelView.DieMoveRequested -= OnDieMoveRequested;
            assignmentPanelView.RerollRequested -= OnRerollRequested;
            assignmentPanelView.RationToggled -= OnRationToggled;
            settlerListView.PersonClicked -= settlerView.Open;
            settlerListView.TakeBackRequested -= OnDieTakeBackRequested;
            settlerListView.RerollRequested -= OnRerollRequested;
            settlerListView.RationToggled -= OnRationToggled;
            assignmentPanelView.WorkshopRequested -= workshopView.Open;
            workshopView.OrderRequested -= OnWorkshopOrderRequested;
            workshopView.SectorRequested -= OnSectorRequested;
            settlementDayView.PortionChosen -= OnPortionChosen;
            settlementUpgradesView.BuildRequested -= OnBuildRequested;
            settlementUpgradesView.CancelRequested -= OnBuildCancelRequested;
            expeditionPanelView.PlanRequested -= OnPlanExpeditionRequested;
            expeditionPanelView.CancelRequested -= OnCancelExpeditionRequested;
            expeditionDecisionView.OptionChosen -= OnExpeditionOptionChosen;
            expeditionDecisionView.RerollRequested -= OnPoolRerollRequested;
            endingView.NewGameRequested -= OnNewGameRequested;
            startScreenView.KitChosen -= OnStartingKitChosen;
            assignmentPanelView.PersonClicked -= settlerView.Open;
            journalView.MapRequested -= OnMapRequested;
            journalView.PageRequested -= diaryPageView.Open;
            diaryPageView.MapRequested -= OnMapRequested;
            diaryPageView.Read -= OnPageRead;
        }

        private void RenderViews()
        {
            foreach (GameView view in views)
                view.Render(state);
            assignmentPanelView.undoButton.interactable = commandHistory.CanUndo(state);
        }

        // Przycisk fazy: gdy zalecane czynności nie są zrobione (PhaseReadiness), najpierw "Na pewno?".
        public void OnNextPhaseClicked()
        {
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
            if (state.Phase != Phase.Day || state.IsOver)
                AutoSave();
            RenderViews();
        }

        // "+ wstaw": najlepsza pasująca wolna kość (DiceRules.SuggestedDie).
        private void OnAssignRequested(int residentId, string targetId)
        {
            if (!AssignmentRules.CanAssignAny(state, residentId, targetId))
                return;
            Resident resident = AssignmentRules.FindResident(state, residentId);
            Execute(new AssignDieCommand(residentId, DiceRules.SuggestedDie(state, resident, targetId), targetId));
        }

        private void OnDieTakeBackRequested(int residentId, int dieIndex)
        {
            OnDieMoveRequested(residentId, dieIndex, null);
        }

        // Upuszczenie kości: na pole (położenie albo przeniesienie z innego pola) albo do wolnych (cel null = zdjęcie).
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
            RenderViews();
        }

        // Przerzutu nie da się cofnąć; historia znika, bo cofnięcie wcześniejszego zdjęcia kości położyłoby ją
        // z nową wartością tam, gdzie ta wartość by nie przeszła (np. Opieka 4+).
        private void OnRerollRequested(int residentId, int dieIndex)
        {
            if (!DiceRules.CanReroll(state, residentId, dieIndex))
                return;
            new RerollDieCommand(residentId, dieIndex).Execute(state);
            commandHistory.Clear();
            RenderViews();
        }

        private void Execute(IUndoableCommand command)
        {
            command.Execute(state);
            commandHistory.Add(command);
            RenderViews();
        }

        // Wybór, który zmienia się kolejnym wyborem, więc nie trafia pod przycisk Cofnij.
        private void Choose(ICommand command)
        {
            command.Execute(state);
            RenderViews();
        }

        private void OnWorkshopOrderRequested(WorkshopOrder order, int crafterId)
        {
            if (WorkshopRules.BlockReason(state, order) == WorkshopBlockReason.None
                && WorkshopRules.CrafterBlockReason(state, order, crafterId) == AssignBlockReason.None)
                Choose(new SetWorkshopOrderCommand(order, crafterId));
        }

        private void OnSectorRequested(int sectorId)
        {
            OnMapRequested(sectorId);
        }

        // null: sama mapa, bez zaznaczania strefy.
        private void OnMapRequested(int? sectorId)
        {
            centerTabs.ShowLabyrinth();
            if (sectorId.HasValue)
                expeditionPanelView.ShowSector(sectorId.Value);
        }

        private void OnPageRead(Landmark landmark)
        {
            new ReadPageCommand(landmark).Execute(state);
            AutoSave();
            RenderViews();
        }

        // Decyzja otwierająca grę: bez cofania, zapis od razu.
        private void OnStartingKitChosen(string equipmentId)
        {
            if (!state.StartingKits.Contains(equipmentId))
                return;
            new ChooseStartingKitCommand(equipmentId).Execute(state);
            AutoSave();
            RenderViews();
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
            RenderViews();
        }

        private void OnCancelExpeditionRequested(int expeditionId)
        {
            var command = new CancelExpeditionCommand(expeditionId);
            command.Execute(state);
            commandHistory.Add(command);
            RenderViews();
        }

        // Decyzja w labiryncie nie trafia do historii: skutek może losować (kto ranny), cofnięcie pozwalałoby losować do skutku.
        private void OnExpeditionOptionChosen(int expeditionId, string optionId, IReadOnlyList<int> dice, int? memberId)
        {
            new ResolveExpeditionEventCommand(expeditionId, optionId, dice, memberId).Execute(state);
            AutoSave();
            RenderViews();
        }

        // Zapis od razu: bez niego wczytanie gry dawałoby przerzut jeszcze raz.
        private void OnPoolRerollRequested(int expeditionId, int dieIndex)
        {
            new RerollPoolDieCommand(expeditionId, dieIndex).Execute(state);
            AutoSave();
            RenderViews();
        }

        private void OnUndoButtonClicked()
        {
            if (commandHistory.CanUndo(state))
                commandHistory.Remove(state);
            RenderViews();
        }
    }
}