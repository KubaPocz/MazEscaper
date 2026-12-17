using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno decyzji w labiryncie (GDD 7.1), układ z planszy: nagłówek "Wyprawa do B2 · zdarzenie 2 z 3"
    /// z paskami postępu, miejsce na ilustrację zdarzenia, tytuł i opis, pasek czasu misji z ekipą, opcje
    /// (nazwa, pod nią szansa i koszt czasu). Otwiera się samo, gdy ekipa czeka na rozkaz; zamknięte wraca
    /// z karty wyprawy. Zmienia: tylko własne UI. Wybór wysyła zdarzeniem OptionChosen do GameController.
    /// </summary>
    public class ExpeditionDecisionView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private RectTransform optionsContainer;
        [SerializeField] private Button optionPrefab;

        public event Action<int, string> OptionChosen;

        private readonly List<Button> optionButtons = new List<Button>();
        private GameState state;
        private ExpeditionEventInstance shown;

        public override void Render(GameState gameState)
        {
            state = gameState;
            Expedition expedition = ExpeditionEventRules.PendingDecision(state);
            ExpeditionEventInstance pending = expedition != null && state.Phase != Phase.Evening ? expedition.PendingEvent : null;
            if (pending == null)
            {
                shown = null;
                window.Close();
                return;
            }

            headerText.text = UiExpeditionText.DecisionHeader(expedition);
            steps.Show(expedition);
            titleText.text = pending.Definition.Name;
            string history = UiExpeditionText.History(expedition);
            bodyText.text = UiExpeditionText.WithName(state, pending.Definition.Description, pending.SubjectId)
                + (history.Length > 0 ? $"\n{UiStyle.Secondary(history)}" : "");
            infoText.text = UiExpeditionText.MissionInfo(state, expedition);
            ShowOptions(expedition, pending);
            if (shown != pending)
            {
                shown = pending;
                window.Open();
            }
        }

        public void Open()
        {
            if (shown != null)
                window.Open();
        }

        private void ShowOptions(Expedition expedition, ExpeditionEventInstance pending)
        {
            int count = pending.Definition.Options.Count;
            while (optionButtons.Count < count)
            {
                Button button = Instantiate(optionPrefab, optionsContainer);
                int index = optionButtons.Count;
                button.onClick.AddListener(() => OnOptionClicked(index));
                optionButtons.Add(button);
            }
            for (int i = 0; i < optionButtons.Count; i++)
            {
                Button button = optionButtons[i];
                button.gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                ExpeditionOptionDefinition option = pending.Definition.Options[i];
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                    label.text = UiExpeditionText.OptionLabel(state, expedition, option);
                TooltipTrigger tooltip = button.GetComponent<TooltipTrigger>();
                if (tooltip != null)
                    tooltip.Text = UiExpeditionText.OptionTooltip(state, pending, option);
            }
        }

        private void OnOptionClicked(int index)
        {
            Expedition expedition = ExpeditionEventRules.PendingDecision(state);
            ExpeditionEventInstance pending = expedition != null ? expedition.PendingEvent : null;
            if (pending == null || index >= pending.Definition.Options.Count)
                return;
            string optionId = pending.Definition.Options[index].Id;
            if (ExpeditionEventRules.BlockReason(state, expedition.Id, optionId) == ExpeditionChoiceBlockReason.None)
                OptionChosen?.Invoke(expedition.Id, optionId);
        }
    }
}
