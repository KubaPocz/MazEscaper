using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran końca gry (GDD 8.3): wynik, oś dni, los każdej osoby, liczby i wnioski, a na drugiej stronie cały odkryty labirynt.
    /// Strona z wynikiem gra na tle osady (ujęcie: World.SceneShots). Komponent siedzi na zawsze aktywnym obiekcie, włączana jest tylko zasłona (overlay).
    /// Zmienia: tylko własne UI i odkrycia gracza (profil); nową grę zgłasza NewGameRequested. Treść układa EndingBuilder.
    /// </summary>
    public class EndingView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private GameObject summaryPage;
        [SerializeField] private Image icon;
        [SerializeField] private Image iconFrame;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private RectTransform timelineContainer;
        [SerializeField] private TimelineMarkView markPrefab;
        [SerializeField] private RectTransform peopleContainer;
        [SerializeField] private EpilogueCardView personPrefab;
        [SerializeField] private RectTransform numbersContainer;
        [SerializeField] private NumberTileView numberPrefab;
        [SerializeField] private TMP_Text lessonsTitle;
        [SerializeField] private TMP_Text lessonsText;
        [SerializeField] private Button mapButton;
        [SerializeField] private Button againButton;
        [SerializeField] private TMP_Text againLabel;
        [Header("Cały labirynt")]
        [SerializeField] private GameObject mapPage;
        [SerializeField] private LabyrinthMapView map;
        [SerializeField] private Button backButton;

        public event Action NewGameRequested;

        private DiscoveryCodex codex;
        private ViewPool<TimelineMarkView> marks;
        private ViewPool<EpilogueCardView> people;
        private ViewPool<NumberTileView> numbers;
        private GameState state;

        private void Awake()
        {
            codex = new DiscoveryCodex(new PlayerPrefsKnownIdsStore(PlayerPrefsKnownIdsStore.Discoveries));
            marks = new ViewPool<TimelineMarkView>(markPrefab, timelineContainer);
            people = new ViewPool<EpilogueCardView>(personPrefab, peopleContainer);
            numbers = new ViewPool<NumberTileView>(numberPrefab, numbersContainer);
            againButton.onClick.AddListener(() => NewGameRequested?.Invoke());
            mapButton.onClick.AddListener(ShowMap);
            backButton.onClick.AddListener(() => ShowPage(false));
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            overlay.SetActive(state.IsOver);
            if (!state.IsOver)
                return;
            codex.Record(state);
            Show(EndingBuilder.Build(state, codex));
            ShowPage(false);
        }

        private void Show(EndingDetails details)
        {
            icon.sprite = UiItemIcons.Get(details.IconId);
            iconFrame.color = EndingColors.Of(details.Tone);
            titleText.text = details.Title;
            subtitleText.text = details.Subtitle;
            marks.Show(details.Timeline, (view, mark) => view.Show(mark));
            people.Show(details.People, (view, card) => view.Show(card));
            numbers.Show(details.Numbers, (view, number) => view.Show(number.Value, number.Caption));
            lessonsTitle.text = details.LessonsTitle;
            lessonsText.text = details.Lessons;
            againLabel.text = details.AgainLabel;
        }

        private void ShowMap()
        {
            ShowPage(true);
            // Mapa liczy promień ze swojego rozmiaru, a ten jest znany dopiero po ułożeniu włączonej strony.
            Canvas.ForceUpdateCanvases();
            map.Show(EndingMap.Revealed(state), null, null);
        }

        private void ShowPage(bool isMap)
        {
            summaryPage.SetActive(!isMap);
            mapPage.SetActive(isMap);
        }
    }
}
