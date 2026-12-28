using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Warsztatu (GDD 4.10): zakładki Zrób przedmiot, Napraw i Schematy, pasek części, lista i panel wybranego wiersza.
    /// Kliknięta część zamiast listy pokazuje swoją stronę. Otwiera się w każdej fazie; pracować można tylko w dzień.
    /// Zmienia: tylko własne UI i szkic (WorkshopDraft); wybór wysyła zdarzeniem OrderRequested do GameController.
    /// Treść układają WorkshopRows i WorkshopDetailsBuilder, a co wolno, mówi WorkshopRules.
    /// </summary>
    public class WorkshopView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text materialsText;
        [Tooltip("Zakladki w kolejnosci WorkshopTab.")]
        [SerializeField] private Button[] tabs;
        [SerializeField] private TMP_Text[] tabLabels;
        [SerializeField] private TMP_Text partsTitle;
        [SerializeField] private RectTransform partsContainer;
        [SerializeField] private ChoiceTileView partPrefab;
        [SerializeField] private GameObject listPage;
        [SerializeField] private RectTransform sectionsContainer;
        [SerializeField] private WorkshopSectionView sectionPrefab;
        [SerializeField] private Button moreButton;
        [SerializeField] private TMP_Text moreLabel;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private ScrollRect listScroll;
        [SerializeField] private WorkshopDetailsView details;
        [SerializeField] private WorkshopPartPageView partPage;

        public event Action<WorkshopOrder, int> OrderRequested;
        public event Action<int> SectorRequested;

        private readonly WorkshopDraft draft = new WorkshopDraft();
        private ViewPool<ChoiceTileView> parts;
        private ViewPool<WorkshopSectionView> sections;
        private WorkshopTab tab;
        private bool showAll;
        private string partId;
        private GameState state;

        private void Awake()
        {
            window.Opened += OnOpened;
            for (int i = 0; i < tabs.Length; i++)
            {
                var clicked = (WorkshopTab)i;
                tabs[i].onClick.AddListener(() => ShowTab(clicked));
            }
            moreButton.onClick.AddListener(OnMoreClicked);
            parts = new ViewPool<ChoiceTileView>(partPrefab, partsContainer, tile => tile.Clicked += OnPartClicked);
            sections = new ViewPool<WorkshopSectionView>(sectionPrefab, sectionsContainer, section => section.Clicked += OnEntryClicked);
            details.UpgradeClicked += OnUpgradeClicked;
            details.RepairPartClicked += OnRepairPartClicked;
            details.CrafterClicked += OnCrafterClicked;
            details.ReturnPartClicked += OnReturnPartClicked;
            details.MapClicked += OnMapClicked;
            details.ActionClicked += OnActionClicked;
        }

        private void OnDestroy()
        {
            window.Opened -= OnOpened;
            details.UpgradeClicked -= OnUpgradeClicked;
            details.RepairPartClicked -= OnRepairPartClicked;
            details.CrafterClicked -= OnCrafterClicked;
            details.ReturnPartClicked -= OnReturnPartClicked;
            details.MapClicked -= OnMapClicked;
            details.ActionClicked -= OnActionClicked;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        public void Open()
        {
            window.Open();
        }

        // Tak samo bez względu na to, co otworzyło okno (przycisk, nagłówek kolumny, później budynek w osadzie).
        private void OnOpened()
        {
            showAll = false;
            partId = null;
            Select(WorkshopCatalog.Default(state));
        }

        private void ShowTab(WorkshopTab clicked)
        {
            partId = null;
            tab = clicked;
            WorkshopEntry? first = WorkshopCatalog.First(state, clicked);
            if (first.HasValue && draft.Entry.Tab != clicked)
                draft.Start(state, first.Value);
            Refresh();
            listScroll.verticalNormalizedPosition = 1f;
        }

        private void Select(WorkshopEntry entry)
        {
            tab = entry.Tab;
            draft.Start(state, entry);
            Refresh();
        }

        private void Refresh()
        {
            KeepEntryValid();
            draft.DropMissing(state);
            materialsText.text = UiWorkshopText.Materials(state);
            ShowTabs();
            partsTitle.text = $"<b>Twoje czesci: {state.Parts.Total}</b>   Kliknij czesc, zeby zobaczyc, do czego pasuje.";
            parts.Show(WorkshopRows.Parts(state, partId), (view, tile) => view.Show(tile, true));

            listPage.SetActive(partId == null);
            partPage.gameObject.SetActive(partId != null);
            if (partId != null)
                partPage.Show(WorkshopRows.Part(state, partId));
            else
                ShowList();
        }

        // Naprawiana sztuka mogła pójść na wyprawę: wtedy pierwszy wiersz zakładki.
        private void KeepEntryValid()
        {
            if (WorkshopCatalog.Exists(state, draft.Entry))
                return;
            draft.Start(state, WorkshopCatalog.First(state, draft.Entry.Tab) ?? WorkshopCatalog.Default(state));
        }

        private void ShowTabs()
        {
            int used = WorkshopCatalog.Owned(state).FindAll(entry => state.Equipment.Find(entry.ItemId).IsUsed).Count;
            string[] labels = { "Zrob przedmiot", $"Napraw ({used})", $"Schematy ({state.Schematics.Count})" };
            for (int i = 0; i < tabs.Length; i++)
            {
                bool current = partId == null && (int)tab == i;
                tabLabels[i].text = labels[i];
                UiSkin.PaintSurface(tabs[i].image, current ? UiColors.ToggleOn : UiColors.ToggleOff, UiSkin.RowScale);
            }
        }

        private void ShowList()
        {
            List<WorkshopSection> list = WorkshopRows.Sections(state, tab, draft.Entry, showAll);
            sections.Show(list, (view, section) => view.Show(section));
            int hidden = WorkshopRows.HiddenCount(state);
            moreButton.gameObject.SetActive(tab == WorkshopTab.Make && hidden > 0);
            moreLabel.text = showAll ? "Pokaz mniej" : $"Pokaz pozostale {hidden}";
            string note = UiWorkshopText.TabNote(tab);
            noteText.gameObject.SetActive(note.Length > 0);
            noteText.text = note;
            details.Show(draft.Entry.Tab == tab ? WorkshopDetailsBuilder.Build(state, draft) : WorkshopDetailsBuilder.Empty(tab));
        }

        private void OnMoreClicked()
        {
            showAll = !showAll;
            Refresh();
        }

        // Ta sama część jeszcze raz: powrót do listy.
        private void OnPartClicked(string clicked)
        {
            partId = clicked == partId ? null : clicked;
            Refresh();
        }

        private void OnEntryClicked(WorkshopEntry entry)
        {
            Select(entry);
        }

        private void OnUpgradeClicked(string upgradeId)
        {
            draft.ToggleUpgrade(state, upgradeId);
            Refresh();
        }

        private void OnRepairPartClicked(string chosen)
        {
            draft.ChooseRepairPart(chosen);
            Refresh();
        }

        private void OnCrafterClicked(int residentId)
        {
            draft.ChooseCrafter(residentId);
            Refresh();
        }

        private void OnReturnPartClicked()
        {
            draft.SwitchReturnPart(state);
            Refresh();
        }

        private void OnMapClicked(int sectorId)
        {
            window.Close();
            SectorRequested?.Invoke(sectorId);
        }

        private void OnActionClicked()
        {
            if (draft.Entry.Kind == WorkshopEntryKind.ItemSchematic)
            {
                Select(new WorkshopEntry(WorkshopEntryKind.Item, draft.Entry.Id));
                return;
            }
            int? crafter = draft.Crafter(state);
            if (crafter.HasValue)
                OrderRequested?.Invoke(draft.ToOrder(state), crafter.Value);
        }
    }
}
