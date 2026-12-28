using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: nagłówek kolumny tabeli przydziału: stanowisko (plon, pasek do progu, materiał, złoże), dzień wolny albo Warsztat.
    /// Zmienia: tylko własne UI. Kliknięcie nagłówka Warsztatu zgłasza zdarzeniem. Używane przez: AssignmentPanelView.
    /// </summary>
    public class StationHeaderView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text yield;
        [SerializeField] private StationYieldBarView bar;
        [SerializeField] private TMP_Text details;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private Button button;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void ShowStation(GameState state, PositionDefinition position)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            title.text = position.Name;
            yield.gameObject.SetActive(true);
            yield.text = UiStationText.Yield(station);
            bar.Show(station);
            details.text = UiStationText.Details(state, position);
            tooltip.Text = UiTooltips.PositionHeader(state, position);
            button.interactable = false;
        }

        public void ShowRest(GameState state)
        {
            ShowPlain("Dzien wolny", UiText.Colored(UiColors.MutedHex, "1 kosc, caly dzien"), UiTooltips.RestHeader(state), false);
        }

        public void ShowWorkshop(GameState state, ActionDefinition workshop)
        {
            ShowPlain(workshop.Name, UiText.Colored(UiColors.PrimaryHex, UiWorkshopText.OrderLine(state)), UiTooltips.ActionHeader(state, workshop), true);
        }

        private void ShowPlain(string name, string description, string tooltipText, bool clickable)
        {
            title.text = name;
            yield.gameObject.SetActive(false);
            bar.Hide();
            details.text = description;
            tooltip.Text = tooltipText;
            button.interactable = clickable;
        }
    }
}
