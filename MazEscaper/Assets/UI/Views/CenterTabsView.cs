using System;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zakładki środka ekranu: Osada (widok 3D z listą osadników i tabliczkami budynków) i Labirynt (mapa i planowanie wypraw).
    /// Prawa kolumna należy do labiryntu; przy osadzie znika razem z tłem, żeby było widać świat.
    /// Zmienia: tylko widoczność paneli i kolor zakładek.
    /// </summary>
    public class CenterTabsView : GameView
    {
        [SerializeField] private Button settlementTab;
        [SerializeField] private Button labyrinthTab;
        [SerializeField] private GameObject background;
        [SerializeField] private GameObject aside;
        [SerializeField] private GameObject settlementPanel;
        [SerializeField] private GameObject labyrinthPanel;
        [SerializeField] private GameObject labyrinthAside;

        private Phase? lastPhase;

        public event Action<CenterTab> TabChanged;

        public CenterTab Current { get; private set; } = CenterTab.Settlement;

        private void Awake()
        {
            settlementTab.onClick.AddListener(() => Select(CenterTab.Settlement));
            labyrinthTab.onClick.AddListener(() => Select(CenterTab.Labyrinth));
        }

        public override void Render(GameState state)
        {
            if (lastPhase == state.Phase)
                return;
            lastPhase = state.Phase;
            Select(ForPhase(Current, state.Phase, ExpeditionRules.FindActive(state) != null));
        }

        // Kto ogląda osadę, zostaje przy niej. Na mapie zostaje się tylko wieczorem, gdy można zaplanować wyprawę;
        // rano i w dzień praca jest w osadzie.
        public static CenterTab ForPhase(CenterTab current, Phase phase, bool expeditionActive)
        {
            return phase == Phase.Evening && !expeditionActive ? current : CenterTab.Settlement;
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
            labyrinthPanel.SetActive(tab == CenterTab.Labyrinth);
            labyrinthAside.SetActive(tab == CenterTab.Labyrinth);
            settlementTab.targetGraphic.color = TabColor(tab == CenterTab.Settlement);
            labyrinthTab.targetGraphic.color = TabColor(tab == CenterTab.Labyrinth);
            TabChanged?.Invoke(tab);
        }

        private static Color TabColor(bool selected)
        {
            return selected ? UiColors.ToggleOn : UiColors.ToggleOff;
        }
    }
}
