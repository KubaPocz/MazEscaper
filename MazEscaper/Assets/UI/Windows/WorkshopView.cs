using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Warsztatu (GDD 4.10): zakładki Zrób, Napraw i Schematy, lista i panel wybranego wiersza.
    /// Część kliknięta w Magazynie zamiast listy pokazuje swoją stronę. Otwiera się w każdej fazie; pracować można tylko w dzień.
    /// Zmienia: tylko własne UI i szkic (WorkshopDraft); wybór wysyła zdarzeniem OrderRequested do GameController.
    /// Treść układają WorkshopRows i WorkshopDetailsBuilder, a co wolno, mówi WorkshopRules.
    /// </summary>
    public class WorkshopView : GameView
    {
        [SerializeField] private WindowView window;
        [Tooltip("Zakładki w kolejności WorkshopTab.")]
        [SerializeField] private TabStripView tabs;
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
        private ViewPool<WorkshopSectionView> sections;
        private WorkshopTab tab;
        private bool showAll;
        private string partId;
        private GameState state;

        private void Awake()
        {
            window.Opened += OnOpened;
            tabs.Clicked += OnTabClicked;
            moreButton.onClick.AddListener(OnMoreClicked);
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
            tabs.Clicked -= OnTabClicked;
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

        // Strona jednej części: do czego pasuje i skąd ją wziąć.
        public void OpenPart(string id)
        {
            window.Open();
            partId = id;
            Refresh();
        }

        // Tak samo bez względu na to, co otworzyło okno (przycisk albo budynek w osadzie).
        private void OnOpened()
        {
            showAll = false;
            partId = null;
            Select(WorkshopCatalog.Default(state));
        }

        private void OnTabClicked(int index)
        {
            var clicked = (WorkshopTab)index;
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
            ShowTabs();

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
            tabs.SetLabel((int)WorkshopTab.Repair, used > 0 ? $"Napraw  {used}" : "Napraw");
            tabs.SetLabel((int)WorkshopTab.Schematics, state.Schematics.Count > 0 ? $"Schematy  {state.Schematics.Count}" : "Schematy");
            tabs.Select(partId == null ? (int)tab : -1);
        }

        private void ShowList()
        {
            List<WorkshopSection> list = WorkshopRows.Sections(state, tab, draft.Entry, showAll);
            sections.Show(list, (view, section) => view.Show(section));
            int hidden = WorkshopRows.HiddenCount(state);
            moreButton.gameObject.SetActive(tab == WorkshopTab.Make && hidden > 0);
            moreLabel.text = showAll ? "Pokaż mniej" : $"Pozostałe: {hidden}";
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
