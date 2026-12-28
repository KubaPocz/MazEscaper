using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zakładki środkowego panelu: Przydział (dzień) i Labirynt (planowanie wypraw wieczorem).
    /// Prawa kolumna idzie za zakładką: przy przydziale panel "Dzis w osadzie", przy labiryncie wskazówki.
    /// Przy zmianie fazy pokazuje zakładkę, której ta faza potrzebuje; gracz może przełączyć ręcznie.
    /// Zmienia: tylko widoczność paneli i kolor zakładek.
    /// </summary>
    public class CenterTabsView : GameView
    {
        [SerializeField] private Button assignmentTab;
        [SerializeField] private Button labyrinthTab;
        [SerializeField] private GameObject assignmentPanel;
        [SerializeField] private GameObject labyrinthPanel;
        [SerializeField] private GameObject assignmentAside;
        [SerializeField] private GameObject labyrinthAside;

        private Phase? lastPhase;

        private void Awake()
        {
            assignmentTab.onClick.AddListener(() => Select(false));
            labyrinthTab.onClick.AddListener(() => Select(true));
        }

        public override void Render(GameState state)
        {
            // Wieczorem mapa tylko wtedy, gdy można zaplanować wyprawę; w trakcie wyprawy mapa jest schowana
            // (decyzje mają własne okno), dostępna z karty wyprawy albo zakładki.
            if (lastPhase != state.Phase)
            {
                lastPhase = state.Phase;
                Select(state.Phase == Phase.Evening && ExpeditionRules.FindActive(state) == null);
            }
        }

        public void ShowLabyrinth()
        {
            Select(true);
        }

        private void Select(bool labyrinth)
        {
            assignmentPanel.SetActive(!labyrinth);
            labyrinthPanel.SetActive(labyrinth);
            assignmentAside.SetActive(!labyrinth);
            labyrinthAside.SetActive(labyrinth);
            assignmentTab.targetGraphic.color = labyrinth ? UiColors.ToggleOff : UiColors.ToggleOn;
            labyrinthTab.targetGraphic.color = labyrinth ? UiColors.ToggleOn : UiColors.ToggleOff;
        }
    }
}
