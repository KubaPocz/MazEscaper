using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: panel "Dzis w osadzie" obok tabeli przydziału: karty wydarzeń i czynności z miejscem na kość, wybór porcji jedzenia i wejście do ulepszeń.
    /// Które karty widać i co na nich jest, decyduje UiDayCards. Kości na kartach układają wiersze osadników (FindCard).
    /// Zmienia: tylko własne UI; upuszczenie kości i wybór porcji zgłasza zdarzeniami.
    /// Używane przez: AssignmentPanelView (odświeża razem z tabelą), GameController (porcja).
    /// </summary>
    public class SettlementDayView : MonoBehaviour
    {
        [SerializeField] private TMP_Text situationText;
        [SerializeField] private TooltipTrigger situationTooltip;
        [SerializeField] private RectTransform cardContainer;
        [SerializeField] private DayCardView cardPrefab;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private TMP_Text riskText;
        [SerializeField] private GameObject portionSection;
        [SerializeField] private TMP_Text eatersText;
        [SerializeField] private PortionTileView[] portions;

        private readonly List<DayCardView> cards = new List<DayCardView>();

        public event Action<DieView, string> DieDropped;
        public event Action<FoodPortion> PortionChosen;

        private void Awake()
        {
            foreach (PortionTileView portion in portions)
                portion.Clicked += OnPortionClicked;
        }

        private void OnDestroy()
        {
            foreach (PortionTileView portion in portions)
                portion.Clicked -= OnPortionClicked;
        }

        public void Render(GameState state)
        {
            // Przypomnienie sytuacji startowej: działa przez całą grę.
            situationText.gameObject.SetActive(state.Situation != null);
            if (state.Situation != null)
            {
                situationText.text = state.Situation.Name;
                situationTooltip.Text = UiSituationText.Tooltip(state.Situation);
            }
            ShowCards(UiDayCards.Build(state));
            riskText.text = UiDayCards.Risks(state);
            riskText.gameObject.SetActive(riskText.text.Length > 0);

            portionSection.SetActive(state.Phase == Phase.Day);
            int eaters = ExpeditionRules.AtHome(state).Count;
            eatersText.text = UiText.Colored(UiColors.MutedHex, $"{eaters} {(eaters == 1 ? "osoba" : eaters < 5 ? "osoby" : "osob")}");
            foreach (PortionTileView portion in portions)
                portion.Render(state);
        }

        private void ShowCards(List<DayCard> content)
        {
            while (cards.Count < content.Count)
            {
                DayCardView card = Instantiate(cardPrefab, cardContainer);
                card.DieDropped += OnDieDropped;
                cards.Add(card);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i < content.Count);
                if (i < content.Count)
                    cards[i].Show(content[i]);
            }
            emptyText.gameObject.SetActive(content.Count == 0);
        }

        // Karta, na której leżą kości tego celu, albo null.
        public IDicePlace FindCard(string targetId)
        {
            return cards.Find(card => card.gameObject.activeSelf && card.TargetId == targetId);
        }

        public void ShowDragPreview(GameState state, int residentId, int dieIndex)
        {
            foreach (DayCardView card in cards)
            {
                if (card.gameObject.activeSelf)
                    card.ShowDragPreview(state, residentId, dieIndex);
            }
        }

        private void OnDieDropped(DieView die, string targetId)
        {
            DieDropped?.Invoke(die, targetId);
        }

        private void OnPortionClicked(FoodPortion portion)
        {
            PortionChosen?.Invoke(portion);
        }
    }
}
