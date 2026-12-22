using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: karta wyprawy obok przydziału (układ z planszy): tytuł i misja, paski zdarzeń (za nami / czeka /
    /// przed ekipą), czas misji do zmroku, ekipa i dzień powrotu, przycisk decyzji i mapy. Pod kartą notka
    /// "Mapa schowana", gdy ekipa jest w drodze. Bez wyprawy: podpowiedź, że wieczorem planuje się na mapie.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class ExpeditionCardView : GameView
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text missionText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private GameObject progress;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text eventsText;
        [SerializeField] private RectTransform timeFill;
        [SerializeField] private Image timeFillImage;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text crewText;
        [SerializeField] private Button decisionButton;
        [SerializeField] private Button mapButton;
        [SerializeField] private GameObject mapHiddenNote;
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
            Expedition waiting = ExpeditionEventRules.PendingDecision(state);
            bool pending = waiting != null && waiting == active && state.Phase != Phase.Evening;
            bool away = active != null && active.DepartureDay <= state.CurrentDay;

            titleText.text = active == null ? "Nikt nie jest w labiryncie" : away
                ? (active.Mission == MissionType.Escape ? "Osada w labiryncie" : "Ekipa w labiryncie")
                : (active.Mission == MissionType.Escape ? "Ucieczka zaplanowana" : "Wyprawa zaplanowana");
            missionText.text = active != null
                ? $"{UiExpeditionText.MissionName(active.Mission).ToLowerInvariant()} {active.Target.Label}"
                : "";
            hintText.gameObject.SetActive(active == null);
            hintText.text = "Wieczorem wybierz cel na mapie i wyslij ekipe.";
            crewText.gameObject.SetActive(active != null);
            if (active != null)
                crewText.text = UiExpeditionText.CrewLine(state, active);
            progress.SetActive(away);
            mapHiddenNote.SetActive(away);
            decisionButton.gameObject.SetActive(pending);
            if (pending)
                SetLabel(decisionButton, $"Otworz decyzje: {waiting.PendingEvent.Definition.Name}");
            SetLabel(mapButton, active != null ? "Pokaz mape labiryntu" : "Mapa labiryntu");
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
