using System;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zakładki środka ekranu: Osada (widok 3D z listą osadników), Przydział (dzień) i Labirynt (planowanie wypraw wieczorem).
    /// Prawa kolumna idzie za zakładką: przy przydziale panel "Dzis w osadzie", przy labiryncie wskazówki,
    /// a przy osadzie znika razem z tłem, żeby było widać świat.
    /// Przy zmianie fazy pokazuje zakładkę, której ta faza potrzebuje; gracz może przełączyć ręcznie.
    /// Zmienia: tylko widoczność paneli i kolor zakładek.
    /// </summary>
    public class CenterTabsView : GameView
    {
        [SerializeField] private Button settlementTab;
        [SerializeField] private Button assignmentTab;
        [SerializeField] private Button labyrinthTab;
        [SerializeField] private GameObject background;
        [SerializeField] private GameObject aside;
        [SerializeField] private GameObject settlementPanel;
        [SerializeField] private GameObject assignmentPanel;
        [SerializeField] private GameObject labyrinthPanel;
        [SerializeField] private GameObject assignmentAside;
        [SerializeField] private GameObject labyrinthAside;

        private Phase? lastPhase;

        public event Action<CenterTab> TabChanged;

        public CenterTab Current { get; private set; } = CenterTab.Settlement;

        private void Awake()
        {
            settlementTab.onClick.AddListener(() => Select(CenterTab.Settlement));
            assignmentTab.onClick.AddListener(() => Select(CenterTab.Assignment));
            labyrinthTab.onClick.AddListener(() => Select(CenterTab.Labyrinth));
        }

        public override void Render(GameState state)
        {
            if (lastPhase == state.Phase)
                return;
            lastPhase = state.Phase;
            Select(ForPhase(Current, state.Phase, ExpeditionRules.FindActive(state) != null));
        }

        // Kto ogląda osadę, zostaje przy niej. Wieczorem mapa tylko wtedy, gdy można zaplanować wyprawę;
        // w trakcie wyprawy mapa jest schowana (decyzje mają własne okno), dostępna z karty wyprawy albo zakładki.
        public static CenterTab ForPhase(CenterTab current, Phase phase, bool expeditionActive)
        {
            if (current == CenterTab.Settlement)
                return CenterTab.Settlement;
            return phase == Phase.Evening && !expeditionActive ? CenterTab.Labyrinth : CenterTab.Assignment;
        }

        public void ShowLabyrinth()
        {
            Select(CenterTab.Labyrinth);
        }

        private void Select(CenterTab tab)
        {
            Current = tab;
            bool panels = tab != CenterTab.Settlement;
            background.SetActive(panels);
            aside.SetActive(panels);
            settlementPanel.SetActive(!panels);
            assignmentPanel.SetActive(tab == CenterTab.Assignment);
            labyrinthPanel.SetActive(tab == CenterTab.Labyrinth);
            assignmentAside.SetActive(tab == CenterTab.Assignment);
            labyrinthAside.SetActive(tab == CenterTab.Labyrinth);
            settlementTab.targetGraphic.color = TabColor(tab == CenterTab.Settlement);
            assignmentTab.targetGraphic.color = TabColor(tab == CenterTab.Assignment);
            labyrinthTab.targetGraphic.color = TabColor(tab == CenterTab.Labyrinth);
            TabChanged?.Invoke(tab);
        }

        private static Color TabColor(bool selected)
        {
            return selected ? UiColors.ToggleOn : UiColors.ToggleOff;
        }
    }
}
