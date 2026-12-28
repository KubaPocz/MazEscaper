using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta wyprawy obok przydziału (układ z planszy): tytuł i misja, paski zdarzeń (za nami / czeka /
    /// przed ekipą), czas misji do zmroku, ekipa i dzień powrotu, przycisk decyzji i mapy. Bez wyprawy karty nie ma.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class ExpeditionCardView : GameView
    {
        [SerializeField] private GameObject card;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text missionText;
        [SerializeField] private GameObject progress;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text eventsText;
        [SerializeField] private RectTransform timeFill;
        [SerializeField] private Image timeFillImage;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text crewText;
        [SerializeField] private Button decisionButton;
        [SerializeField] private Button mapButton;
        [SerializeField] private ExpeditionDecisionView decisionView;
        [SerializeField] private CenterTabsView tabs;

        private void Awake()
        {
            decisionButton.onClick.AddListener(decisionView.Open);
            mapButton.onClick.AddListener(tabs.ShowLabyrinth);
        }

        public override void Render(GameState state)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            card.SetActive(active != null);
            if (active == null)
                return;
            Expedition waiting = ExpeditionEventRules.PendingDecision(state);
            bool pending = waiting != null && waiting == active && state.Phase != Phase.Evening;
            bool away = active.DepartureDay <= state.CurrentDay;

            titleText.text = away
                ? (active.Mission == MissionType.Escape ? "Osada w labiryncie" : "Ekipa w labiryncie")
                : (active.Mission == MissionType.Escape ? "Ucieczka zaplanowana" : "Wyprawa zaplanowana");
            missionText.text = $"{UiExpeditionText.MissionName(active.Mission).ToLowerInvariant()} {state.Labyrinth.LabelOf(active.Target)}";
            crewText.text = UiExpeditionText.CrewLine(state, active);
            progress.SetActive(away);
            decisionButton.gameObject.SetActive(pending);
            if (pending)
                SetLabel(decisionButton, $"Otworz decyzje: {waiting.PendingEvent.Definition.Name}");
            if (away)
                ShowProgress(state, active);
        }

        private void ShowProgress(GameState state, Expedition expedition)
        {
            steps.Show(expedition);
            eventsText.text = UiExpeditionText.EventCountsText(expedition);
            (int spent, int budget) = UiExpeditionText.MissionTime(state, expedition);
            timeFill.anchorMax = new Vector2(budget > 0 ? Mathf.Clamp01((float)spent / budget) : 1f, 1f);
            bool night = spent > budget;
            timeFillImage.color = night ? UiColors.Danger : UiColors.Text;
            string left = night
                ? UiText.Colored(UiColors.DangerHex, "nocleg w labiryncie")
                : $"do nocy zostaly {budget - spent}";
            timeText.text = $"{spent} z {budget} · {left}";
        }

        private static void SetLabel(Button button, string text)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
        }
    }
}
