using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno decyzji w labiryncie (GDD 7.1), obok ekipy, która stanęła przy zdarzeniu: tytuł, opis, czas misji i opcje.
    /// Osoby mają tabliczki nad swoimi postaciami i stamtąd przeciąga się je na opcję, a w kulminacjach (Komora, brama) kości
    /// z puli ekipy; skutek widać przed wyborem, wybór potwierdza przycisk.
    /// Przy nowym zdarzeniu kamera leci do ekipy, a okno otwiera się, gdy ekipa dojdzie. Gracz może odlecieć: decyzja czeka.
    /// Zmienia: tylko własne UI i szkic wyboru: położenie kości (DicePlacement) i osoby. Wybór i przerzut wysyła zdarzeniami do GameController.
    /// </summary>
    public class ExpeditionDecisionView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private CrewStage stage;
        [SerializeField] private RectTransform card;
        [Tooltip("Ogonek okna: pokazuje na ekipę.")]
        [SerializeField] private RectTransform tail;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private GameObject pool;
        [SerializeField] private TMP_Text poolLabel;
        [SerializeField] private RectTransform poolContainer;
        [Tooltip("Poza oknem, pod paskami ekranu: karty szczegółów osadników zasłaniają tabliczki, nie odwrotnie.")]
        [SerializeField] private RectTransform tagsContainer;
        [SerializeField] private DieDropZone poolDropZone;
        [SerializeField] private Image poolBackground;
        [SerializeField] private DieDropZone rerollDropZone;
        [SerializeField] private Image rerollBackground;
        [SerializeField] private TMP_Text rerollLabel;
        [SerializeField] private DieView diePrefab;
        [SerializeField] private PersonTagView tagPrefab;
        [SerializeField] private float tagGap = 8;
        [SerializeField] private RectTransform optionsContainer;
        [SerializeField] private DecisionOptionView optionPrefab;

        /// <summary>Wyprawa, opcja, kości z puli, które na nią idą, i osoba, która się tym zajmie.</summary>
        public event Action<int, string, IReadOnlyList<int>, int?> OptionChosen;
        public event Action<int, int> RerollRequested;

        private readonly List<DecisionOptionView> options = new List<DecisionOptionView>();
        private readonly List<DieView> dice = new List<DieView>();
        private readonly List<PersonTagView> tags = new List<PersonTagView>();
        private readonly List<Resident> crew = new List<Resident>();
        private readonly DicePlacement placement = new DicePlacement();
        // Osoba położona na opcji (najwyżej jedna naraz); null = nikt.
        private int? actorId;
        private string actorOptionId;
        private GameState state;
        private Expedition expedition;
        private ExpeditionEventInstance shown;
        // Kamera leci do ekipy albo ekipa jeszcze idzie: okno otworzy się na miejscu.
        private bool opening;

        private void Awake()
        {
            poolDropZone.Dropped += OnPoolDropped;
            PersonDrag.Changed += OnPersonDragChanged;
            worldCamera.PlaceChanged += OnPlaceChanged;
            rerollDropZone.Dropped += OnRerollDropped;
        }

        private void OnDestroy()
        {
            poolDropZone.Dropped -= OnPoolDropped;
            PersonDrag.Changed -= OnPersonDragChanged;
            worldCamera.PlaceChanged -= OnPlaceChanged;
            rerollDropZone.Dropped -= OnRerollDropped;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            expedition = state.Phase != Phase.Evening ? ExpeditionEventRules.PendingDecision(state) : null;
            ExpeditionEventInstance pending = expedition != null ? expedition.PendingEvent : null;
            if (pending == null)
            {
                shown = null;
                opening = false;
                window.Close();
                return;
            }

            bool opened = shown != pending;
            if (opened)
            {
                placement.Clear();
                PutPerson(null, null);
                window.Close();
            }
            shown = pending;
            steps.Show(expedition);
            titleText.text = pending.Definition.Name;
            bodyText.text = UiExpeditionText.WithName(state, pending.Definition.Description, pending.SubjectId);
            infoText.text = UiExpeditionText.MissionInfo(state, expedition);
            Refresh();
            if (opened)
                Open();
        }

        /// <summary>Pokazuje ekipę i, gdy już stoi, okno decyzji. Bez czekającej decyzji nic nie robi.</summary>
        public void Open()
        {
            if (shown == null)
                return;
            opening = true;
            worldCamera.Show(WorldPlace.Crew);
        }

        private void Update()
        {
            if (!opening || !stage.HasArrived || worldCamera.Place != WorldPlace.Crew)
                return;
            opening = false;
            window.Open();
        }

        // Okno pokazuje na ekipę, więc bez niej w kadrze się zamyka. Powrót do osady to też rezygnacja z otwierania.
        private void OnPlaceChanged()
        {
            if (worldCamera.Place != WorldPlace.Crew)
                window.Close();
            if (worldCamera.Place == WorldPlace.Settlement)
                opening = false;
        }

        // Po ruchu kamery (Update), żeby tabliczki nie zostawały o klatkę z tyłu.
        private void LateUpdate()
        {
            tagsContainer.gameObject.SetActive(window.IsOpen);
            if (!window.IsOpen)
                return;
            PlaceTags();
            float half = card.rect.height / 2 - tail.rect.height;
            float height = card.InverseTransformPoint(stage.CrewPoint).y - card.rect.center.y;
            tail.anchoredPosition = new Vector2(tail.anchoredPosition.x, Mathf.Clamp(height, -half, half));
        }

        private void Refresh()
        {
            ShowOptions();
            bool dice = shown.Definition.UsesDice;
            pool.SetActive(dice);
            if (dice)
                ShowPool();
            ShowTags(!dice);
            UiSkin.PaintSurface(poolBackground, UiColors.PanelBorder, UiSkin.RowScale);
        }

        private void ShowOptions()
        {
            IReadOnlyList<ExpeditionOptionDefinition> definitions = shown.Definition.Options;
            while (options.Count < definitions.Count)
            {
                DecisionOptionView view = Instantiate(optionPrefab, optionsContainer);
                view.InsertClicked += OnInsertClicked;
                view.ConfirmClicked += OnConfirmClicked;
                view.ActorRemoved += OnActorRemoved;
                view.DieDropped += OnOptionDropped;
                view.PersonDropped += OnOptionPersonDropped;
                options.Add(view);
            }
            for (int i = 0; i < options.Count; i++)
            {
                options[i].gameObject.SetActive(i < definitions.Count);
                if (i < definitions.Count)
                    options[i].Bind(state, expedition, definitions[i], placement.On(definitions[i].Id),
                        actorOptionId == definitions[i].Id ? AssignmentRules.FindResident(state, actorId.Value) : null);
            }
        }

        // Kości puli to stałe widoki: Refresh wkłada każdą na jej opcję albo do puli; wydane zostają przygaszone.
        private void ShowPool()
        {
            ExpeditionDicePool crewDice = expedition.Dice;
            poolLabel.text = UiExpeditionText.PoolLabel(crewDice);
            while (dice.Count < crewDice.Dice.Count)
                dice.Add(CreateDie());
            for (int i = 0; i < dice.Count; i++)
            {
                DieView die = dice[i];
                bool used = i < crewDice.Dice.Count;
                die.gameObject.SetActive(used);
                if (!used)
                    continue;
                if (!die.IsDragging)
                {
                    DecisionOptionView option = OptionView(placement.OptionOf(i));
                    die.transform.SetParent(option != null ? option.DiceContainer : poolContainer, false);
                    die.transform.SetAsLastSibling();
                }
                die.BindPlain(i, crewDice.Dice[i].Value, crewDice.IsFree(i));
            }

            rerollDropZone.gameObject.SetActive(crewDice.RerollsLeft > 0);
            rerollLabel.text = $"Przerzuć ({crewDice.RerollsLeft})";
            UiSkin.PaintSurface(rerollBackground, UiColors.ControlBorder, UiSkin.PillScale);
        }

        // Tabliczki nad postaciami; kto już się czymś zajmował (albo sam potrzebuje pomocy), jest przygaszony.
        private void ShowTags(bool visible)
        {
            crew.Clear();
            if (visible)
                crew.AddRange(state.Residents.FindAll(resident => expedition.Includes(resident.Id)));
            while (tags.Count < crew.Count)
                tags.Add(Instantiate(tagPrefab, tagsContainer));
            for (int i = 0; i < tags.Count; i++)
            {
                tags[i].gameObject.SetActive(i < crew.Count);
                if (i >= crew.Count)
                    continue;
                Resident resident = crew[i];
                bool free = !expedition.HasActed(resident.Id) && shown.SubjectId != resident.Id;
                tags[i].Person.Bind(resident.Id, UiPortraits.Of(state, resident.Id), free, !free);
                tags[i].Person.ShowDetails(UiExpeditionText.PersonToken(state, expedition, resident), (float)resident.Stress / state.Config.MaxStress,
                    SettlerRowBuilder.StressMarks(state.Config), UiExpeditionText.PersonTooltip(state, expedition, resident));
                tags[i].ShowTrait(resident.TraitOf(TraitKind.Labyrinth)?.Name ?? "");
            }
        }

        // Płótno leży na ekranie (Overlay), więc jego współrzędne świata to piksele.
        private void PlaceTags()
        {
            if (crew.Count == 0)
                return;
            var anchors = new List<Vector2>();
            foreach (Resident resident in crew)
                anchors.Add(stage.HeadPoint(resident.Id) ?? stage.CrewPoint);
            Vector2 size = Vector2.Scale(tags[0].Rect.rect.size, tags[0].Rect.lossyScale);
            List<Vector2> places = TagSpread.Apart(anchors, size, tagGap * tags[0].Rect.lossyScale.y);
            for (int i = 0; i < crew.Count; i++)
                tags[i].Rect.position = new Vector3(Mathf.Round(places[i].x), Mathf.Round(places[i].y), 0);
        }

        private void PutPerson(int? residentId, string optionId)
        {
            actorId = residentId;
            actorOptionId = optionId;
        }

        private void OnPersonDragChanged()
        {
            if (shown == null || !window.IsOpen)
                return;
            if (PersonDrag.Current == null)
            {
                Refresh();
                return;
            }
            foreach (DecisionOptionView option in options)
                option.ShowPersonPreview(PersonDrag.Current.ResidentId);
        }

        // Osoba, która nie może się tym zająć, wraca tam, skąd ją wzięto.
        private void OnOptionPersonDropped(PersonTokenView person, string optionId)
        {
            ExpeditionOptionDefinition option = shown != null ? shown.Definition.FindOption(optionId) : null;
            if (option != null && ExpeditionEventRules.AbleMembers(state, expedition, option).Exists(member => member.Id == person.ResidentId))
            {
                PutPerson(person.ResidentId, optionId);
                Refresh();
            }
        }

        private void OnActorRemoved(string optionId)
        {
            PutPerson(null, null);
            Refresh();
        }

        private DieView CreateDie()
        {
            DieView die = Instantiate(diePrefab, poolContainer);
            die.DragStarted += OnDieDragStarted;
            die.DragEnded += OnDieDragEnded;
            die.Clicked += OnDieClicked;
            return die;
        }

        private DecisionOptionView OptionView(string optionId)
        {
            return optionId != null ? options.Find(view => view.gameObject.activeSelf && view.OptionId == optionId) : null;
        }

        private void OnDieDragStarted(DieView die)
        {
            if (!expedition.Dice.IsFree(die.DieIndex))
                return;
            int value = expedition.Dice.Dice[die.DieIndex].Value;
            foreach (DecisionOptionView option in options)
                option.ShowDragPreview(value);
            if (placement.OptionOf(die.DieIndex) != null)
                UiSkin.PaintSurface(poolBackground, UiColors.DropTarget, UiSkin.RowScale);
            if (ExpeditionDiceRules.CanReroll(state, expedition, die.DieIndex))
                UiSkin.PaintSurface(rerollBackground, UiColors.DropTarget, UiSkin.PillScale);
        }

        private void OnDieDragEnded(DieView die)
        {
            if (shown != null)
                Refresh();
        }

        // Kość, która nie spełni wymagania, wraca tam, skąd ją wzięto.
        private void OnOptionDropped(DieView die, string optionId)
        {
            ExpeditionOptionDefinition option = shown != null ? shown.Definition.FindOption(optionId) : null;
            if (option == null || !expedition.Dice.IsFree(die.DieIndex)
                || ExpeditionEventRules.CrewSize(state, expedition) < option.MinCrew)
                return;
            DiceRequirement requirement = ExpeditionDiceRules.Requirement(state, expedition, option);
            if (!requirement.Accepts(expedition.Dice.Dice[die.DieIndex].Value))
                return;
            placement.Put(die.DieIndex, optionId, requirement.MaxDice);
            Refresh();
        }

        private void OnPoolDropped(DieView die)
        {
            placement.Remove(die.DieIndex);
            if (shown != null)
                Refresh();
        }

        private void OnDieClicked(DieView die)
        {
            if (shown == null || placement.OptionOf(die.DieIndex) == null)
                return;
            placement.Remove(die.DieIndex);
            Refresh();
        }

        private void OnRerollDropped(DieView die)
        {
            if (shown == null || !ExpeditionDiceRules.CanReroll(state, expedition, die.DieIndex))
                return;
            // Nowa wartość mogłaby nie pasować tam, gdzie kość leżała.
            placement.Remove(die.DieIndex);
            RerollRequested?.Invoke(expedition.Id, die.DieIndex);
        }

        private void OnInsertClicked(string optionId)
        {
            ExpeditionOptionDefinition option = shown.Definition.FindOption(optionId);
            if (option.NeedsMember)
            {
                PutPerson(ExpeditionEventRules.SuggestMember(state, expedition, option)?.Id, optionId);
                Refresh();
                return;
            }
            List<int> best = ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option));
            if (best == null)
                return;
            placement.Fill(optionId, best);
            Refresh();
        }

        private void OnConfirmClicked(string optionId)
        {
            var chosen = new List<int>(placement.On(optionId));
            int? member = actorOptionId == optionId ? actorId : null;
            if (ExpeditionEventRules.BlockReason(state, expedition.Id, optionId, chosen, member) == ExpeditionChoiceBlockReason.None)
                OptionChosen?.Invoke(expedition.Id, optionId, chosen, member);
        }
    }
}
