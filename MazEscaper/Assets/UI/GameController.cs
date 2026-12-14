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
            assignmentPanelView.EatFirstToggled += OnEatFirstToggled;
            assignmentPanelView.undoButton.onClick.AddListener(OnUndoButtonClicked);
        }

        void OnDestroy()
        {
            assignmentPanelView.AssignRequested -= OnAssignRequested;
            assignmentPanelView.RemoveRequested -= OnRemoveRequested;
            assignmentPanelView.EatFirstToggled -= OnEatFirstToggled;
        }

        private void RenderViews()
        {
            foreach (GameView view in views)
                view.Render(state);
            assignmentPanelView.undoButton.interactable = commandHistory.CanUndo;
        }

        public void OnNextPhaseClicked()
        {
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

        private void OnEatFirstToggled(int residentId)
        {
            var command = new ToggleEatFirstCommand(residentId);
            command.Execute(state);
            commandHistory.Add(command);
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