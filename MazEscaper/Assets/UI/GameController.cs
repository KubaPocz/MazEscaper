using System.Collections.Generic;
using UnityEngine;
using Core;
using Data;
using Random = UnityEngine.Random;

namespace UI
{
    public class GameController : MonoBehaviour
    {
        [SerializeField] private GameConfigAsset configAsset;
        [SerializeField] private GameContentAsset contentAsset;
        [SerializeField] private int fixedSeed = 0;
        [SerializeField] private List<GameView> views = new List<GameView>();
        [SerializeField] private AssignmentPanelView assignmentPanelView;
        [SerializeField] private ExpeditionPanelView expeditionPanelView;

        private CommandHistory commandHistory;
        private GameState state;

        private void Start()
        {
            commandHistory = new CommandHistory();
            ILogSink logger = new UnityLogSink();
            GameConfig config = configAsset.ToConfig();
            int seed = fixedSeed != 0
                ? fixedSeed
                : Random.Range(1, int.MaxValue);

            logger.Log($"Seed: {seed}");
            state = new GameState(config, new SeededRandom(seed), contentAsset.ToContent());
            RenderViews();
            
            assignmentPanelView.AssignRequested += OnAssignRequested;
            assignmentPanelView.RemoveRequested += OnRemoveRequested;
            assignmentPanelView.RationToggled += OnRationToggled;
            assignmentPanelView.undoButton.onClick.AddListener(OnUndoButtonClicked);
            expeditionPanelView.PlanRequested += OnPlanExpeditionRequested;
            expeditionPanelView.CancelRequested += OnCancelExpeditionRequested;
            expeditionPanelView.OptionChosen += OnExpeditionOptionChosen;
        }

        void OnDestroy()
        {
            assignmentPanelView.AssignRequested -= OnAssignRequested;
            assignmentPanelView.RemoveRequested -= OnRemoveRequested;
            assignmentPanelView.RationToggled -= OnRationToggled;
            expeditionPanelView.PlanRequested -= OnPlanExpeditionRequested;
            expeditionPanelView.CancelRequested -= OnCancelExpeditionRequested;
            expeditionPanelView.OptionChosen -= OnExpeditionOptionChosen;
        }

        private void RenderViews()
        {
            foreach (GameView view in views)
                view.Render(state);
            assignmentPanelView.undoButton.interactable = commandHistory.CanUndo;
        }

        public void OnNextPhaseClicked()
        {
            if (!PhaseRules.CanAdvance(state))
                return;
            var advancePhaseCommand = new AdvancePhaseCommand();
            advancePhaseCommand.Execute(state);
            commandHistory.Clear();
            RenderViews();
        }

        private void OnAssignRequested(int residentId, string positionId)
        {
            AssignPointCommand command = new AssignPointCommand(residentId, positionId);
            command.Execute(state);
            commandHistory.Add(command);
            RenderViews();
        }
        private void OnRemoveRequested(int residentId, string positionId)
        {
            RemovePointCommand command = new RemovePointCommand(residentId, positionId);
            command.Execute(state);
            commandHistory.Add(command);
            RenderViews();
        }

        private void OnRationToggled(int residentId)
        {
            var command = new ToggleRationCommand(residentId);
            command.Execute(state);
            commandHistory.Add(command);
            RenderViews();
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

        // Decyzja w labiryncie nie trafia do historii: wynik to rzut, cofnięcie pozwalałoby losować do skutku.
        private void OnExpeditionOptionChosen(int expeditionId, string optionId)
        {
            new ResolveExpeditionEventCommand(expeditionId, optionId).Execute(state);
            RenderViews();
        }

        private void OnUndoButtonClicked()
        {
            if(commandHistory.CanUndo)
                commandHistory.Remove(state);
            RenderViews();
        }
    }
}