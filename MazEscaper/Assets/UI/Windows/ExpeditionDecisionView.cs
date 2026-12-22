using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno decyzji w labiryncie (GDD 7.1): nagłówek "Wyprawa do B2 · zdarzenie 2 z 3" z paskami postępu,
    /// miejsce na ilustrację, tytuł i opis, pasek czasu misji z ekipą, pula kości ekipy i opcje. Kości przeciąga się
    /// z puli na opcję (jak w osadzie), skutek widać przed wyborem, wybór potwierdza przycisk Zatwierdz.
    /// Otwiera się samo, gdy ekipa czeka na rozkaz; zamknięte wraca z karty wyprawy.
    /// Zmienia: tylko własne UI i szkic położenia kości (DicePlacement). Wybór i przerzut wysyła zdarzeniami do GameController.
    /// </summary>
    public class ExpeditionDecisionView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text headerText;
        [SerializeField] private ExpeditionStepsView steps;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private TMP_Text poolLabel;
        [SerializeField] private RectTransform poolContainer;
        [SerializeField] private DieDropZone poolDropZone;
        [SerializeField] private Image poolBackground;
        [SerializeField] private DieDropZone rerollDropZone;
        [SerializeField] private Image rerollBackground;
        [SerializeField] private TMP_Text rerollLabel;
        [SerializeField] private DieView diePrefab;
        [SerializeField] private RectTransform optionsContainer;
        [SerializeField] private DecisionOptionView optionPrefab;

        /// <summary>Wyprawa, opcja i kości z puli, które na nią idą.</summary>
        public event Action<int, string, IReadOnlyList<int>> OptionChosen;
        public event Action<int, int> RerollRequested;

        private readonly List<DecisionOptionView> options = new List<DecisionOptionView>();
        private readonly List<DieView> dice = new List<DieView>();
        private readonly DicePlacement placement = new DicePlacement();
        private GameState state;
        private Expedition expedition;
        private ExpeditionEventInstance shown;

        private void Awake()
        {
            poolDropZone.Dropped += OnPoolDropped;
            rerollDropZone.Dropped += OnRerollDropped;
        }

        private void OnDestroy()
        {
            poolDropZone.Dropped -= OnPoolDropped;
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
                window.Close();
                return;
            }

            bool opened = shown != pending;
            if (opened)
                placement.Clear();
            shown = pending;
            headerText.text = UiExpeditionText.DecisionHeader(expedition);
            steps.Show(expedition);
            titleText.text = pending.Definition.Name;
            string history = UiExpeditionText.History(expedition);
            bodyText.text = UiExpeditionText.WithName(state, pending.Definition.Description, pending.SubjectId)
                + (history.Length > 0 ? $"\n{UiStyle.Secondary(history)}" : "");
            infoText.text = UiExpeditionText.MissionInfo(state, expedition);
            Refresh();
            if (opened)
                window.Open();
        }

        public void Open()
        {
            if (shown != null)
                window.Open();
        }

        private void Refresh()
        {
            ShowOptions();
            ShowPool();
        }

        private void ShowOptions()
        {
            IReadOnlyList<ExpeditionOptionDefinition> definitions = shown.Definition.Options;
            while (options.Count < definitions.Count)
            {
                DecisionOptionView view = Instantiate(optionPrefab, optionsContainer);
                view.InsertClicked += OnInsertClicked;
                view.ConfirmClicked += OnConfirmClicked;
                view.DieDropped += OnOptionDropped;
                options.Add(view);
            }
            for (int i = 0; i < options.Count; i++)
            {
                options[i].gameObject.SetActive(i < definitions.Count);
                if (i < definitions.Count)
                    options[i].Bind(state, expedition, definitions[i], placement.On(definitions[i].Id));
            }
        }

        // Kości puli to stałe widoki: Refresh wkłada każdą na jej opcję albo do puli; wydane zostają przygaszone.
        private void ShowPool()
        {
            ExpeditionDicePool pool = expedition.Dice;
            poolLabel.text = UiExpeditionText.PoolLabel(pool);
            while (dice.Count < pool.Dice.Count)
                dice.Add(CreateDie());
            for (int i = 0; i < dice.Count; i++)
            {
                DieView die = dice[i];
                bool used = i < pool.Dice.Count;
                die.gameObject.SetActive(used);
                if (!used)
                    continue;
                if (!die.IsDragging)
                {
                    DecisionOptionView option = OptionView(placement.OptionOf(i));
                    die.transform.SetParent(option != null ? option.DiceContainer : poolContainer, false);
                    die.transform.SetAsLastSibling();
                }
                die.BindPlain(i, pool.Dice[i].Value, pool.IsFree(i));
            }
            UiSkin.PaintSurface(poolBackground, UiColors.PanelBorder, UiSkin.RowScale);

            rerollDropZone.gameObject.SetActive(pool.RerollsLeft > 0);
            rerollLabel.text = $"Przerzuc ({pool.RerollsLeft})";
            UiSkin.PaintSurface(rerollBackground, UiColors.ControlBorder, UiSkin.PillScale);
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
        }

        private void OnPoolDropped(DieView die)
        {
            placement.Remove(die.DieIndex);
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
            List<int> best = ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option));
            if (best == null)
                return;
            placement.Fill(optionId, best);
            Refresh();
        }

        private void OnConfirmClicked(string optionId)
        {
            var chosen = new List<int>(placement.On(optionId));
            if (ExpeditionEventRules.BlockReason(state, expedition.Id, optionId, chosen) == ExpeditionChoiceBlockReason.None)
                OptionChosen?.Invoke(expedition.Id, optionId, chosen);
        }
    }
}
