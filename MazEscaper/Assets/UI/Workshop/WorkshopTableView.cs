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
    /// Rola: Warsztat jako stół (próba): kartka z tym, co powstaje i kto to robi, oraz karty przedmiotów. Części i kamerę pokazuje World.WorkshopTable.
    /// Szkic i zasady są te same co w oknie Warsztatu (WorkshopDraft, WorkshopRules); naprawa i schematy zostają w tamtym oknie.
    /// Zmienia: tylko własne UI, szkic i widoczność interfejsu osady pod stołem; wybór wysyła zdarzeniem OrderRequested do GameController.
    /// </summary>
    public class WorkshopTableView : GameView
    {
        // Atrament na papierze: kolory z ciemnych okien byłyby tu nieczytelne.
        private const string GoodInk = "#3C6B3F";
        private const string BadInk = "#A2351F";

        [SerializeField] private WindowView window;
        [SerializeField] private CanvasGroup content;
        [Tooltip("Interfejs osady, który znika, gdy kamera stoi nad stołem.")]
        [SerializeField] private CanvasGroup[] hidden;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private TMP_Text recipeText;
        [SerializeField] private TMP_Text upgradesText;
        [SerializeField] private TMP_Text crafterText;
        [Tooltip("Podpowiedź pod kursorem albo powód, dla którego część nie pasuje.")]
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button otherWorkButton;
        [SerializeField] private PaperTileView tilePrefab;
        [SerializeField] private PaperTileView personPrefab;
        [SerializeField] private RectTransform cards;
        [SerializeField] private RectTransform people;
        [SerializeField] private TableLabelView labelPrefab;
        [Tooltip("Napis kredą na płachcie: nagłówki i podpisy miejsc na ulepszenia.")]
        [SerializeField] private TableLabelView headingPrefab;
        [SerializeField] private RectTransform labels;

        private ViewPool<PaperTileView> cardViews;
        private ViewPool<PaperTileView> personViews;
        private readonly List<TableLabelView> labelViews = new List<TableLabelView>();
        private readonly List<TableLabelView> headingViews = new List<TableLabelView>();
        private string refusal = "";
        private string refusedPartId;

        public event Action<WorkshopOrder, int> OrderRequested;
        public event Action OtherWorkRequested;
        /// <summary>Inny przedmiot, ulepszenie albo stan gry: części na stole trzeba ułożyć od nowa.</summary>
        public event Action Changed;
        public event Action Opened;
        public event Action Closed;

        public GameState State { get; private set; }
        public WorkshopDraft Draft { get; } = new WorkshopDraft();
        public bool IsOpen => window.IsOpen;

        private void Awake()
        {
            cardViews = new ViewPool<PaperTileView>(tilePrefab, cards, view => view.Clicked += OnCardClicked);
            personViews = new ViewPool<PaperTileView>(personPrefab, people, view => view.Clicked += OnPersonClicked);
            actionButton.onClick.AddListener(OnActionClicked);
            closeButton.onClick.AddListener(window.Close);
            otherWorkButton.onClick.AddListener(() => OtherWorkRequested?.Invoke());
            window.Opened += OnOpened;
            window.Closed += OnClosed;
        }

        private void OnDestroy()
        {
            window.Opened -= OnOpened;
            window.Closed -= OnClosed;
        }

        public override void Render(GameState gameState)
        {
            State = gameState;
            if (IsOpen)
                Refresh();
        }

        public void Open()
        {
            window.Open();
        }

        /// <summary>Jak bardzo widać stół (0..1): interfejs osady znika tak samo, jak zbliża się kamera.</summary>
        public void SetStrength(float strength)
        {
            content.alpha = Mathf.InverseLerp(0.6f, 1, strength);
            foreach (CanvasGroup group in hidden)
            {
                group.alpha = 1 - Mathf.Clamp01(strength * 2);
                group.blocksRaycasts = !IsOpen;
                group.interactable = !IsOpen;
            }
        }

        /// <summary>Gracz dołożył część albo ją zdjął.</summary>
        public void Use(string partId)
        {
            WorkshopBlockReason reason = WorkshopTableParts.InRecipe(State, Draft, partId) && !Draft.Upgrades.Contains(partId)
                && WorkshopTableParts.Loose(State, Draft, partId) == 0 ? WorkshopBlockReason.None : Toggle(partId);
            Refresh();
            refusal = Refusal(partId, reason);
            refusedPartId = partId;
            hintText.text = Hint();
        }

        // Miejsc jest tyle, ile ma wybrana osoba, a nie najlepsza w osadzie.
        private WorkshopBlockReason Toggle(string partId)
        {
            bool full = !Draft.Upgrades.Contains(partId) && Draft.Upgrades.Count >= WorkshopTableParts.Slots(State, Draft);
            WorkshopBlockReason reason = Draft.UpgradeBlockReason(State, partId);
            return full && reason == WorkshopBlockReason.None ? WorkshopBlockReason.NoFreeSlot : Draft.ToggleUpgrade(State, partId);
        }

        // Bez kursora nad częścią: powód odmowy albo co można teraz zrobić.
        private string Hint()
        {
            if (refusal.Length > 0)
                return refusal;
            bool free = Draft.Upgrades.Count < WorkshopTableParts.Slots(State, Draft);
            return free && WorkshopTableParts.Item(State, Draft).UpgradePartIds.Any(id => Draft.UpgradeBlockReason(State, id) == WorkshopBlockReason.None)
                ? "Możesz ulepszyć: kliknij jasną część albo przeciągnij ją na plus" : "";
        }

        /// <summary>Podpowiedź o części pod kursorem; null, gdy kursor jest gdzie indziej.</summary>
        public void Point(string partId)
        {
            // Powód odmowy zostaje, dopóki kursor nie trafi na inną część.
            if (partId == null || refusal.Length > 0 && partId == refusedPartId)
            {
                hintText.text = Hint();
                return;
            }
            refusal = "";
            PartDefinition part = State.Content.FindPart(partId);
            EquipmentDefinition item = WorkshopTableParts.Item(State, Draft);
            if (State.Parts.Count(partId) == 0)
                hintText.text = $"Nie masz: {part.Name}. {PartSource.Find(State, partId).Text}";
            else
                hintText.text = item.UpgradePartIds.Contains(partId)
                    ? $"{part.Name} jako ulepszenie: {UiWorkshopText.UpgradeEffect(State.Content, part)}"
                    : $"{part.Name}: do tego przedmiotu {(item.NeedsPart(partId) ? "tylko na przepis" : "nie pasuje")}";
        }

        /// <summary>Podpowiedź o pustym miejscu na ulepszenie: po co jest i skąd się wzięło.</summary>
        public void PointSlot(int index)
        {
            refusal = "";
            hintText.text = $"Miejsce na ulepszenie, możesz je pominąć ({WorkshopTableParts.SlotSource(State, Draft, index)})";
        }

        /// <summary>Taśma pod częścią: nazwa, a pod nią, co część da temu przedmiotowi. Jasna, gdy część tu pasuje.</summary>
        public void ShowPartLabel(int index, string partId, Vector2 screenPoint, float strength)
        {
            PartDefinition part = State.Content.FindPart(partId);
            int loose = WorkshopTableParts.Loose(State, Draft, partId);
            bool fits = Fits(partId);
            string note = "";
            if (Draft.Upgrades.Contains(partId))
                note = "dołożone";
            else if (fits)
                note = loose > 0 ? UiWorkshopText.UpgradeShort(State.Content, part) : WorkshopTableParts.InRecipe(State, Draft, partId) ? "idzie na przepis" : "nie masz";
            string text = loose > 1 ? $"{part.Name} ×{loose}" : part.Name;
            if (note.Length > 0)
                text += $"\n<size=80%><color={(note == "nie masz" ? BadInk : GoodInk)}>{note}</color></size>";
            LabelAt(labelViews, labelPrefab, index).Show(text, fits, screenPoint, strength);
        }

        public void ShowHeading(int index, string text, Vector2 screenPoint, float strength)
        {
            LabelAt(headingViews, headingPrefab, index).Show(text, true, screenPoint, strength);
        }

        /// <summary>Czy część można dołożyć do wybranego przedmiotu jako ulepszenie.</summary>
        public bool Fits(string partId)
        {
            return WorkshopTableParts.Item(State, Draft).UpgradePartIds.Contains(partId);
        }

        private TableLabelView LabelAt(List<TableLabelView> views, TableLabelView prefab, int index)
        {
            while (views.Count <= index)
                views.Add(Instantiate(prefab, labels));
            return views[index];
        }

        private void OnOpened()
        {
            WorkshopEntry entry = WorkshopCatalog.Default(State);
            Choose(entry.Kind == WorkshopEntryKind.Item ? entry : WorkshopCatalog.First(State, WorkshopTab.Make).Value);
            Opened?.Invoke();
        }

        private void OnClosed()
        {
            foreach (CanvasGroup group in hidden)
            {
                group.blocksRaycasts = true;
                group.interactable = true;
            }
            Closed?.Invoke();
        }

        private void Choose(WorkshopEntry entry)
        {
            Draft.Start(State, entry);
            refusal = "";
            hintText.text = "";
            Refresh();
        }

        private void Refresh()
        {
            Draft.DropMissing(State);
            WorkshopDetails details = WorkshopDetailsBuilder.Build(State, Draft);
            EquipmentDefinition item = WorkshopTableParts.Item(State, Draft);
            titleText.text = item.Name;
            effectText.text = $"{item.Description}\n{Plain(details.Effect)}{(details.Badge.Length > 0 ? ", " + Plain(details.Badge) : "")}";
            recipeText.text = string.Join("\n", details.Recipe.Select(box => box.Owned ? $"{box.Name}  <color={GoodInk}>jest</color>" : $"{box.Name}  <color={BadInk}>brakuje</color>"));
            upgradesText.text = UpgradesLine(item, details);
            crafterText.text = details.Crafters.Count > 0 ? $"Kto to zrobi? Cały dzień pracy\n<size=85%>{WorkshopTableParts.SlotsByPerson(State, Draft)}</size>" : "";
            // Osobę z mniejszą liczbą miejsc też można wskazać: nadmiar ulepszeń wróci na płachtę.
            foreach (TileContent tile in details.Crafters)
                tile.Enabled |= WorkshopRules.CrafterBlockReason(State, Draft.ToOrder(State), int.Parse(tile.Key)) == AssignBlockReason.NeedsCraftsman;
            personViews.Show(details.Crafters, (view, tile) => view.Show(tile));
            cardViews.Show(WorkshopTableParts.Cards(State, Draft), (view, tile) => view.Show(tile));
            actionText.text = Plain(details.Button);
            actionButton.interactable = details.CanClick;
            Changed?.Invoke();
        }

        private string UpgradesLine(EquipmentDefinition item, WorkshopDetails details)
        {
            if (!WorkshopRules.HasRecipe(State, item))
                return Plain(details.SourceTitle + "\n" + details.SourceText);
            if (Draft.Upgrades.Count == 0)
                return "Ulepszenie: brak";
            return "Ulepszenie:\n+ " + string.Join("\n+ ", Draft.Upgrades.Select(id =>
                $"{UiWorkshopText.PartName(State.Content, id)}: {UiWorkshopText.UpgradeShort(State.Content, State.Content.FindPart(id))}"));
        }

        private string Refusal(string partId, WorkshopBlockReason reason)
        {
            string part = UiWorkshopText.PartName(State.Content, partId);
            string item = WorkshopTableParts.Item(State, Draft).Name;
            switch (reason)
            {
                case WorkshopBlockReason.None: return "";
                case WorkshopBlockReason.UpgradeDoesNotFit: return $"{part} nie pasuje. {item}, możliwe ulepszenia: {UiWorkshopText.PartNames(State.Content, WorkshopTableParts.Item(State, Draft).UpgradePartIds)}";
                case WorkshopBlockReason.NoFreeSlot: return NoSlot();
                case WorkshopBlockReason.UpgradeRepeated: return $"{part} już tu jest";
                case WorkshopBlockReason.PartMissing: return "Najpierw potrzebne są obie części z przepisu";
                default: return $"Nie masz zapasowej części: {part}";
            }
        }

        private string NoSlot()
        {
            if (!Draft.Crafter(State).HasValue)
                return Plain(WorkshopDetailsBuilder.Build(State, Draft).Button);
            return Draft.Upgrades.Count >= WorkshopRules.UpgradeSlots(State, WorkshopTableParts.Item(State, Draft))
                ? "Wszystkie miejsca zajęte. Kliknij ulepszenie, żeby je zdjąć."
                : $"Miejsce zajęte. {WorkshopTableParts.SlotsByPerson(State, Draft)}.";
        }

        // Bez kolorów i pogrubień z ciemnych okien.
        private static string Plain(string text)
        {
            return System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", "");
        }

        private void OnCardClicked(string itemId)
        {
            Choose(new WorkshopEntry(WorkshopEntryKind.Item, itemId));
        }

        private void OnPersonClicked(string residentId)
        {
            WorkshopTableParts.ChooseCrafter(State, Draft, int.Parse(residentId));
            refusal = "";
            Refresh();
        }

        private void OnActionClicked()
        {
            int? crafter = Draft.Crafter(State);
            if (crafter.HasValue)
                OrderRequested?.Invoke(Draft.ToOrder(State), crafter.Value);
        }
    }
}
