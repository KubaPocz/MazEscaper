using System;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: panel obok makiety labiryntu: czego szukamy (zakładki), co o tym wiadomo i przycisk mapy 2D.
    /// Zmienia: tylko własne UI i wspólny wybór celu. Używane przez: GameController.
    /// </summary>
    public class LabyrinthSearchView : GameView
    {
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private TabStripView goalTabs;
        [SerializeField] private HintsCardView hints;
        [SerializeField] private Button mapButton;

        private GameState state;

        public event Action MapRequested;

        private void Awake()
        {
            goalTabs.Clicked += selection.ShowGoal;
            mapButton.onClick.AddListener(() => MapRequested?.Invoke());
        }

        // Panel jest włączony tylko nad labiryntem, a wybór może się zmienić, gdy jest ukryty.
        private void OnEnable()
        {
            selection.Changed += Refresh;
            if (state != null)
                Refresh();
        }

        private void OnDisable()
        {
            selection.Changed -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void Refresh()
        {
            goalTabs.Select(selection.GoalTab);
            hints.Show(state, selection.Goal);
        }
    }
}
