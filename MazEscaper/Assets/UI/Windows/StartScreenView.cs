using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: ekran nowej gry (GDD 4.10, 4.11, 5.10) na tle ogniska w osadzie: jaka jest sytuacja startowa, kim są osadnicy przy ogniu,
    /// czego pragną i który z dwóch kompletów części zabierają. Opisy pokazuje klawisz szczegółów (DetailsOnly).
    /// Komponent siedzi na zawsze aktywnym obiekcie, włączana jest tylko zasłona (overlay).
    /// Zmienia: tylko własne UI; wybór wysyła zdarzeniem KitChosen do GameController.
    /// </summary>
    public class StartScreenView : GameView
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private TMP_Text introText;
        [SerializeField] private GameObject situationCard;
        [SerializeField] private Image situationIcon;
        [SerializeField] private TMP_Text situationName;
        [SerializeField] private TMP_Text situationEasier;
        [SerializeField] private TMP_Text situationHarder;
        [SerializeField] private TMP_Text wishesNote;
        [SerializeField] private RectTransform kitsContainer;
        [SerializeField] private StartKitView kitPrefab;
        [SerializeField] private Button startButton;
        [Header("Osoby przy ognisku")]
        [SerializeField] private SettlerStage stage;
        [SerializeField] private StartTagView tagPrefab;
        [Tooltip("Obszar tabliczek: lewe stoją przy lewym brzegu, prawe przy prawym.")]
        [SerializeField] private RectTransform tagsArea;
        [SerializeField] private float tagGap = 12;
        [SerializeField] private float tagWidth = 360;
        [Tooltip("Szerzej ze szczegółami, żeby trzy osoby zmieściły się jedna pod drugą.")]
        [SerializeField] private float detailsTagWidth = 500;
        [Tooltip("O tyle wyżej kończą się lewe tabliczki: pod nimi jest podpowiedź o Shifcie.")]
        [SerializeField] private float hintHeight = 62;

        public event Action<string> KitChosen;

        private readonly List<StartTagView> tagViews = new List<StartTagView>();
        private ViewPool<StartTagView> tags;
        private ViewPool<StartKitView> kits;
        private GameState state;
        private string selectedId;
        private bool open;
        // Tabliczki ustawiają się raz, a potem ruszają się tylko linie: inaczej drżałyby razem z postaciami.
        private bool placed;
        private Vector2 placedArea;

        private void Awake()
        {
            tags = new ViewPool<StartTagView>(tagPrefab, tagsArea, tagViews.Add);
            kits = new ViewPool<StartKitView>(kitPrefab, kitsContainer, kit => kit.Clicked += OnKitClicked);
            startButton.onClick.AddListener(() => KitChosen?.Invoke(selectedId));
            DetailsMode.Changed += OnDetailsChanged;
        }

        private void OnDestroy()
        {
            DetailsMode.Changed -= OnDetailsChanged;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            open = state.StartingKits.Count > 0 && !menu.IsOpen;
            overlay.SetActive(open);
            placed = false;
            if (open)
                Refresh();
        }

        // Po ruchu postaci i kamery.
        private void LateUpdate()
        {
            if (!open)
                return;
            if (!placed || placedArea != tagsArea.rect.size)
                PlaceTags();
            foreach (StartTagView view in tagViews)
            {
                Vector2? head = stage.HeadPoint(view.ResidentId);
                if (view.gameObject.activeSelf && head.HasValue)
                    view.Join(head.Value);
            }
        }

        private void Refresh()
        {
            if (!state.StartingKits.Contains(selectedId))
                selectedId = state.StartingKits[0];
            introText.text = $"{SituationRules.ClosingDays(state)} dni do zamknięcia labiryntu";
            ShowSituation(state.Situation);
            wishesNote.text = state.Config.HasWishes ? $"Spełnione pragnienie: {UiWishText.Reward(state.Config)}. Niespełnione nic nie kosztuje." : "";
            tags.Show(state.Residents, (view, resident) => view.Show(state, resident));
            kits.Show(state.StartingKits, (view, id) => view.Show(state.Content, state.Content.FindEquipment(id), id == selectedId));
        }

        private void ShowSituation(StartingSituationDefinition situation)
        {
            situationCard.SetActive(situation != null);
            if (situation == null)
                return;
            situationIcon.sprite = UiItemIcons.Get(situation.Id);
            situationName.text = situation.Name;
            situationEasier.text = situation.EasierText;
            situationHarder.text = situation.HarderText;
        }

        private void PlaceTags()
        {
            float width = DetailsMode.Shown ? detailsTagWidth : tagWidth;
            foreach (StartTagView view in tagViews)
                ((RectTransform)view.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            // Wysokości tabliczek i miejsca głów są znane dopiero po ułożeniu.
            Canvas.ForceUpdateCanvases();
            List<(StartTagView View, Vector2 Head)> people = new List<(StartTagView, Vector2)>();
            foreach (StartTagView view in tagViews)
            {
                Vector2? head = stage.HeadPoint(view.ResidentId);
                if (view.gameObject.activeSelf && head.HasValue)
                    people.Add((view, tagsArea.InverseTransformPoint(head.Value)));
            }
            HashSet<int> left = TagColumn.LeftOf(people.ConvertAll(person => person.Head.x), tagsArea.rect.center.x);
            PlaceColumn(people.FindAll(person => left.Contains(people.IndexOf(person))), 0);
            PlaceColumn(people.FindAll(person => !left.Contains(people.IndexOf(person))), 1);
            placed = true;
            placedArea = tagsArea.rect.size;
        }

        // side: 0 lewy brzeg obszaru, 1 prawy.
        private void PlaceColumn(List<(StartTagView View, Vector2 Head)> people, float side)
        {
            people.Sort((a, b) => b.Head.y.CompareTo(a.Head.y));
            List<float> heights = people.ConvertAll(person => ((RectTransform)person.View.transform).rect.height);
            List<float> centers = TagColumn.Place(people.ConvertAll(person => person.Head.y), heights, tagGap, tagsArea.rect.yMin + (side == 0 ? hintHeight : 0), tagsArea.rect.yMax);
            for (int i = 0; i < people.Count; i++)
            {
                var rect = (RectTransform)people[i].View.transform;
                rect.pivot = new Vector2(side, 0.5f);
                rect.localPosition = new Vector3(Mathf.Lerp(tagsArea.rect.xMin, tagsArea.rect.xMax, side), centers[i]);
            }
        }

        private void OnDetailsChanged(bool shown)
        {
            placed = false;
        }

        private void OnKitClicked(string equipmentId)
        {
            selectedId = equipmentId;
            Refresh();
        }
    }
}
