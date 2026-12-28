using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: panel wysłanej wyprawy obok labiryntu: postęp, czas, kto niesie co i jak się trzyma, co już zebrali, a nocą obóz.
    /// Wieczorem przed wyjściem można ją stąd odwołać, a gdy ekipa czeka na decyzję, otworzyć ją.
    /// Znika na czas okna decyzji, bo stoi ono w tym samym miejscu.
    /// Zmienia: tylko własne UI; chęci gracza zgłasza zdarzeniami. Używane przez: GameController.
    /// </summary>
    public class ExpeditionRoadView : GameView
    {
        [SerializeField] private GameObject card;
        [SerializeField] private WindowView decisionWindow;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject progress;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text eventsText;
        [SerializeField] private RectTransform rowsContainer;
        [SerializeField] private InfoRowView rowPrefab;
        [SerializeField] private RectTransform membersContainer;
        [SerializeField] private RoadMemberView memberPrefab;
        [SerializeField] private TMP_Text outcomeText;
        [SerializeField] private Button decisionButton;
        [SerializeField] private Button cancelButton;

        private ViewPool<InfoRowView> rows;
        private ViewPool<RoadMemberView> members;
        private GameState state;
        private Expedition expedition;

        public event Action DecisionRequested;
        public event Action<Expedition> CancelRequested;

        private void Awake()
        {
            decisionButton.onClick.AddListener(() => DecisionRequested?.Invoke());
            cancelButton.onClick.AddListener(() => CancelRequested?.Invoke(expedition));
            decisionWindow.Opened += ShowCard;
            decisionWindow.Closed += ShowCard;
        }

        private void OnDestroy()
        {
            decisionWindow.Opened -= ShowCard;
            decisionWindow.Closed -= ShowCard;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            expedition = ExpeditionRules.FindActive(state);
            if (expedition != null)
                Refresh();
            ShowCard();
        }

        private void ShowCard()
        {
            card.SetActive(expedition != null && !decisionWindow.IsOpen);
        }

        private void Refresh()
        {
            bool camping = UiExpeditionRoad.IsCamping(state, expedition);
            title.text = UiExpeditionRoad.Title(state, expedition);
            string events = camping ? "" : UiExpeditionRoad.Events(expedition);
            progress.SetActive(events.Length > 0);
            eventsText.text = events;
            steps.Show(expedition);
            rows ??= new ViewPool<InfoRowView>(rowPrefab, rowsContainer);
            rows.Show(UiExpeditionRoad.Rows(state, expedition), (view, row) => view.Show(row.caption, row.value));
            List<Resident> crew = expedition.MemberIds.Select(id => AssignmentRules.FindResident(state, id)).Where(member => member != null).ToList();
            members ??= new ViewPool<RoadMemberView>(memberPrefab, membersContainer);
            List<EquipmentItem> items = expedition.Items.Where(item => !item.IsWornOut).ToList();
            members.Show(crew, (view, member) => view.Show(state, member, CrewLoads.Of(expedition.MemberIds, items, member.Id), camping));
            string outcome = camping ? "" : UiExpeditionRoad.LastOutcome(expedition);
            outcomeText.gameObject.SetActive(outcome.Length > 0);
            outcomeText.text = outcome;
            decisionButton.gameObject.SetActive(state.Phase == Phase.Day && ExpeditionEventRules.PendingDecision(state) == expedition);
            cancelButton.gameObject.SetActive(state.Phase == Phase.Evening && CancelExpeditionCommand.CanCancel(state, expedition));
        }
    }
}
