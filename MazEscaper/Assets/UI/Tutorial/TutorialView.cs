using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: samouczek pierwszego dnia: jedna krótka podpowiedź naraz, przy tym, o czym mówi, z niebieską ramką na celu.
    /// Kolejność kroków trzyma TutorialProgress. Podpowiedź znika pod każdym otwartym oknem i nie łapie myszy poza swoim przyciskiem.
    /// Zmienia: własne UI i ustawienie "Samouczek" (wyłącza je na końcu). Używane przez: GameController (lista widoków).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TutorialView : GameView
    {
        [SerializeField] private SettingsService settings;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private GameObject content;
        [Header("Podpowiedź")]
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Image[] dots;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text closeLabel;
        [Header("Wskazanie celu")]
        [SerializeField] private RectTransform firstFrame;
        [SerializeField] private RectTransform secondFrame;
        [SerializeField] private RectTransform ring;
        [SerializeField] private TutorialArrow arrow;
        [SerializeField] private float frameMargin = 6;
        [SerializeField] private float cardGap = 14;
        [SerializeField] private float screenMargin = 19;
        [Header("Cele")]
        [SerializeField] private SettlerListView settlers;
        [SerializeField] private PlacesView places;
        [Tooltip("Stanowisko, na które trafia pierwsza kość.")]
        [SerializeField] private string placeId = "farm";
        [SerializeField] private RectTransform detailsHint;
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private LabyrinthStage labyrinth;
        [SerializeField] private RectTransform labyrinthButton;
        [SerializeField] private RectTransform labyrinthPanel;
        [SerializeField] private RectTransform nextPhaseButton;
        [Tooltip("Notatka nad przyciskiem fazy: podpowiedź staje nad nią.")]
        [SerializeField] private RectTransform nextPhaseNote;
        [SerializeField] private RectTransform resourceBox;
        [SerializeField] private WindowGroup windowGroup;
        [SerializeField] private WindowView reportWindow;
        [SerializeField] private RectTransform reportPanel;

        private GameState state;
        private TutorialProgress progress;
        private TutorialStep? shown;

        private bool AboveSettlement => worldCamera.Place == WorldPlace.Settlement;

        private void Awake()
        {
            content.SetActive(false);
            closeButton.onClick.AddListener(Finish);
        }

        private void OnEnable()
        {
            DetailsMode.Changed += OnDetailsChanged;
            selection.Changed += OnZoneChanged;
            settings.Changed += OnSettingsChanged;
            reportWindow.Closed += OnReportClosed;
        }

        private void OnDisable()
        {
            DetailsMode.Changed -= OnDetailsChanged;
            selection.Changed -= OnZoneChanged;
            settings.Changed -= OnSettingsChanged;
            reportWindow.Closed -= OnReportClosed;
        }

        public override void Render(GameState gameState)
        {
            if (state != gameState)
                progress = null;
            state = gameState;
            if (progress == null && settings.Current.Tutorial && TutorialProgress.CanStart(state))
                progress = new TutorialProgress();
            if (progress == null)
                return;
            progress.Follow(state);
            if (!progress.Step.HasValue)
                Finish();
        }

        // Po ruchu kamery i układzie tabliczek.
        private void LateUpdate()
        {
            TutorialStep? step = progress != null && CanShow(progress.Step) ? progress.Step : null;
            content.SetActive(step.HasValue);
            if (!step.HasValue)
                return;
            if (shown != step)
                Write(step.Value);
            shown = step;
            Point(step.Value);
        }

        private bool CanShow(TutorialStep? step)
        {
            if (!step.HasValue || menu.IsOpen || GamePause.Active)
                return false;
            if (step == TutorialStep.Report)
                return reportWindow.IsOpen;
            return !windowGroup.HasOpen && (step != TutorialStep.Die || AboveSettlement);
        }

        private void Write(TutorialStep step)
        {
            titleText.text = TutorialText.Title(step);
            bodyText.text = TutorialText.Body(step);
            for (int i = 0; i < dots.Length; i++)
                dots[i].color = i <= (int)step ? UiColors.Primary : UiColors.ControlBorder;
            bool last = step == TutorialStep.Report;
            closeLabel.text = last ? "Zamknij" : "Pomiń samouczek";
            UiSkin.PaintSurface(closeButton.image, last ? UiColors.Primary : UiColors.ToggleOff, UiSkin.RowScale);
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
        }

        private void Point(TutorialStep step)
        {
            Rect? first = null;
            Rect? second = null;
            Rect? circle = null;
            Rect beside = default;
            Vector2 side = Vector2.up;
            switch (step)
            {
                case TutorialStep.Die:
                    first = settlers.FreeDiceArea;
                    second = places.AreaOf(placeId);
                    beside = second ?? default;
                    side = Vector2.down;
                    break;
                case TutorialStep.Details:
                    first = beside = UiRects.OnScreen(detailsHint);
                    break;
                case TutorialStep.Labyrinth when AboveSettlement:
                    first = beside = UiRects.OnScreen(labyrinthButton);
                    side = Vector2.down;
                    break;
                case TutorialStep.Labyrinth:
                    circle = labyrinth.FirstRing;
                    beside = UiRects.OnScreen(labyrinthPanel);
                    side = Vector2.down;
                    break;
                case TutorialStep.EndDay:
                    first = UiRects.OnScreen(nextPhaseButton);
                    second = UiRects.OnScreen(resourceBox);
                    beside = nextPhaseNote.gameObject.activeInHierarchy ? UiRects.Union(first.Value, UiRects.OnScreen(nextPhaseNote)) : first.Value;
                    break;
                case TutorialStep.Report:
                    first = beside = UiRects.OnScreen(reportPanel);
                    side = Vector2.left;
                    break;
            }
            float scale = card.lossyScale.x;
            Mark(firstFrame, first, frameMargin);
            Mark(secondFrame, second, frameMargin);
            Mark(ring, circle, 0);
            bool joined = step == TutorialStep.Die && first.HasValue && second.HasValue;
            arrow.gameObject.SetActive(joined);
            if (joined)
                arrow.Join(arrow.transform.InverseTransformPoint(new Vector2(first.Value.xMax + frameMargin * scale, first.Value.center.y)),
                    arrow.transform.InverseTransformPoint(new Vector2(second.Value.center.x, second.Value.yMax + frameMargin * 2 * scale)));
            card.position = TutorialPlacement.Beside(beside, card.rect.size * scale, side, cardGap * scale,
                UiRects.Grown(new Rect(0, 0, Screen.width, Screen.height), -screenMargin * scale));
        }

        private static void Mark(RectTransform mark, Rect? target, float margin)
        {
            mark.gameObject.SetActive(target.HasValue);
            if (!target.HasValue)
                return;
            float scale = mark.lossyScale.x;
            mark.position = target.Value.center;
            mark.sizeDelta = target.Value.size / scale + Vector2.one * (margin * 2);
        }

        private void Finish()
        {
            progress = null;
            shown = null;
            settings.Change(changed => changed.Tutorial = false);
        }

        // Włączony w ustawieniach pierwszego dnia rusza od razu; później czeka na nową grę.
        private void OnSettingsChanged()
        {
            if (!settings.Current.Tutorial)
                progress = null;
            else if (state != null)
                Render(state);
        }

        private void OnDetailsChanged(bool detailsShown)
        {
            if (detailsShown && shown == TutorialStep.Details)
                progress?.SawDetails();
        }

        private void OnZoneChanged()
        {
            if (selection.SectorId.HasValue)
                progress?.PickedZone();
        }

        private void OnReportClosed()
        {
            if (progress != null && progress.Step == TutorialStep.Report)
                Finish();
        }
    }
}
