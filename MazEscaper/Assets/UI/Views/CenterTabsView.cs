using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zakładki środkowego panelu: Przydział (dzień) i Labirynt (planowanie wypraw wieczorem).
    /// Przy zmianie fazy pokazuje zakładkę, której ta faza potrzebuje; gracz może przełączyć ręcznie.
    /// Zmienia: tylko widoczność paneli i kolor zakładek.
    /// </summary>
    public class CenterTabsView : GameView
    {
        [SerializeField] private Button assignmentTab;
        [SerializeField] private Button labyrinthTab;
        [SerializeField] private GameObject assignmentPanel;
        [SerializeField] private GameObject labyrinthPanel;

        private Phase? lastPhase;

        private void Awake()
        {
            assignmentTab.onClick.AddListener(() => Select(false));
            labyrinthTab.onClick.AddListener(() => Select(true));
        }

        public override void Render(GameState state)
        {
            if (lastPhase == state.Phase)
                return;
            lastPhase = state.Phase;
            Select(state.Phase == Phase.Evening);
        }

        private void Select(bool labyrinth)
        {
            assignmentPanel.SetActive(!labyrinth);
            labyrinthPanel.SetActive(labyrinth);
            assignmentTab.targetGraphic.color = labyrinth ? UiColors.ToggleOff : UiColors.ToggleOn;
            labyrinthTab.targetGraphic.color = labyrinth ? UiColors.ToggleOn : UiColors.ToggleOff;
        }
    }
}
