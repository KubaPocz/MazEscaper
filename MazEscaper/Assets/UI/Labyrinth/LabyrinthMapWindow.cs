using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: okno z mapą 2D labiryntu: podgląd stref, wskazówek i drogi. Wybór celu jest wspólny z makietą 3D
    /// (LabyrinthSelection), a opis wybranej strefy i przycisk planu pokazuje karta strefy obok mapy.
    /// Zmienia: tylko własne UI i wspólny wybór. Używane przez: GameController.
    /// </summary>
    public class LabyrinthMapWindow : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private LabyrinthMapView map;
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private TabStripView goalTabs;
        [SerializeField] private HintsCardView hints;

        private GameState state;

        private void Awake()
        {
            map.SectorClicked += selection.Toggle;
            goalTabs.Clicked += selection.ShowGoal;
            selection.Changed += Refresh;
        }

        private void OnDestroy()
        {
            selection.Changed -= Refresh;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        public void Open()
        {
            window.Open();
        }

        private void Refresh()
        {
            goalTabs.Select(selection.GoalTab);
            hints.Show(state, selection.Goal);
            map.Show(state, selection.SectorId, ExpeditionRules.FindActive(state), selection.Goal);
        }
    }
}
