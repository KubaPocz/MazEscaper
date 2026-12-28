using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno Warsztatu (GDD 4.10): zakładka Części oraz zakładka Przedmioty i schematy z ikonami, a z prawej opis wybranej
    /// ikony (WorkshopDetailsView). Otwiera je w każdej fazie przycisk Warsztat na górnym pasku, a w dzień także nagłówek kolumny.
    /// Zlecenie wybiera się tylko w dzień; rzecz powstaje dopiero, gdy ktoś położy kość w kolumnie Warsztat.
    /// Zmienia: tylko własne UI i szkic zlecenia (WorkshopDraft); wybór wysyła zdarzeniem OrderRequested do GameController.
    /// Co leży w zakładkach, mówi WorkshopCatalog, co wolno, WorkshopRules, a co napisać, UiWorkshopText.
    /// </summary>
    public class WorkshopView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text materialsText;
        [SerializeField] private Button partsTab;
        [SerializeField] private Button itemsTab;
        [SerializeField] private GameObject partsPage;
        [SerializeField] private GameObject itemsPage;
        [SerializeField] private RectTransform partsContainer;
        [SerializeField] private TMP_Text noPartsText;
        [SerializeField] private TMP_Text craftableTitle;
        [SerializeField] private RectTransform craftableContainer;
        [SerializeField] private TMP_Text missingTitle;
        [SerializeField] private RectTransform missingContainer;
        [SerializeField] private TMP_Text schematicsTitle;
        [SerializeField] private RectTransform schematicsContainer;
        [SerializeField] private WorkshopTileView tilePrefab;
        [SerializeField] private WorkshopDetailsView details;

        public event Action<WorkshopOrder> OrderRequested;

        private readonly Dictionary<RectTransform, List<WorkshopTileView>> tiles = new Dictionary<RectTransform, List<WorkshopTileView>>();
        private readonly WorkshopDraft draft = new WorkshopDraft();
        private bool showParts;
        // Każda zakładka pamięta swój wybór.
        private WorkshopEntry selectedPart;
        private WorkshopEntry selectedItem;
        private string message = "";
        private GameState state;

        private void Awake()
        {
            window.Opened += OnOpened;
            partsTab.onClick.AddListener(() => ShowTab(true));
            itemsTab.onClick.AddListener(() => ShowTab(false));
            details.UpgradeAdded += OnUpgradeAdded;
            details.UpgradeRemoved += OnUpgradeRemoved;
            details.ReturnPartClicked += OnReturnPartClicked;
            details.OrderClicked += OnOrderClicked;
            details.DragEnded += Refresh;
        }

        private void OnDestroy()
        {
            window.Opened -= OnOpened;
            details.UpgradeAdded -= OnUpgradeAdded;
            details.UpgradeRemoved -= OnUpgradeRemoved;
            details.ReturnPartClicked -= OnReturnPartClicked;
            details.OrderClicked -= OnOrderClicked;
            details.DragEnded -= Refresh;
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
            showParts = false;
            Select(WorkshopCatalog.Default(state));
            Refresh();
        }

        private void ShowTab(bool parts)
        {
            showParts = parts;
            message = "";
            Refresh();
        }

        private void Select(WorkshopEntry entry)
        {
            message = "";
            if (entry.Kind == WorkshopEntryKind.Part)
            {
                selectedPart = entry;
                return;
            }
            selectedItem = entry;
            if (entry.Kind == WorkshopEntryKind.Item)
                draft.Start(state, entry.Id);
        }

        private void Refresh()
        {
            materialsText.text = UiWorkshopText.Materials(state);
            UiSkin.PaintSurface(partsTab.image, showParts ? UiColors.ToggleOn : UiColors.ToggleOff, UiSkin.RowScale);
            UiSkin.PaintSurface(itemsTab.image, showParts ? UiColors.ToggleOff : UiColors.ToggleOn, UiSkin.RowScale);
            partsPage.SetActive(showParts);
            itemsPage.SetActive(!showParts);
            if (showParts)
                ShowPartsPage();
            else
                ShowItemsPage();
        }

        private void ShowPartsPage()
        {
            List<WorkshopEntry> parts = WorkshopCatalog.Parts(state);
            noPartsText.gameObject.SetActive(parts.Count == 0);
            // Wybrana część mogła się zużyć: wtedy opis przechodzi na pierwszą, która jest.
            if (parts.Count > 0 && !parts.Contains(selectedPart))
                selectedPart = parts[0];
            ShowTiles(partsContainer, parts, selectedPart, false);
            if (parts.Count == 0)
            {
                details.ShowText(null, "", "");
                return;
            }
            PartDefinition part = state.Content.FindPart(selectedPart.Id);
            details.ShowText(part.Id, part.Name, UiWorkshopText.PartDetails(state, part));
        }

        private void ShowItemsPage()
        {
            ShowSection(craftableTitle, craftableContainer, WorkshopCatalog.Items(state, true), false);
            ShowSection(missingTitle, missingContainer, WorkshopCatalog.Items(state, false), true);
            ShowSection(schematicsTitle, schematicsContainer, WorkshopCatalog.Schematics(state), false);
            details.ShowText(selectedItem.Id, UiWorkshopText.EntryName(state.Content, selectedItem), ItemsBody());
            if (selectedItem.Kind == WorkshopEntryKind.Item && WorkshopRules.HasRecipe(state, state.Content.FindEquipment(selectedItem.Id)))
                details.ShowUpgrades(state, draft);
            ShowOrder();
        }

        private string ItemsBody()
        {
            if (selectedItem.Kind == WorkshopEntryKind.PartSchematic)
                return UiWorkshopText.PartSchematicDetails(state, state.Content.FindPart(selectedItem.Id));
            EquipmentDefinition item = state.Content.FindEquipment(selectedItem.Id);
            if (selectedItem.Kind == WorkshopEntryKind.ItemSchematic)
                return UiWorkshopText.ItemSchematicDetails(state, item);
            // Wieczorem część mogła odejść razem z gotowym przedmiotem.
            draft.DropMissing(state);
            return UiWorkshopText.ItemDetails(state, item, draft.Upgrades);
        }

        private void ShowSection(TMP_Text title, RectTransform container, List<WorkshopEntry> entries, bool missing)
        {
            title.gameObject.SetActive(entries.Count > 0);
            container.gameObject.SetActive(entries.Count > 0);
            ShowTiles(container, entries, selectedItem, missing);
        }

        private void ShowTiles(RectTransform container, List<WorkshopEntry> entries, WorkshopEntry selected, bool missing)
        {
            if (!tiles.TryGetValue(container, out List<WorkshopTileView> views))
                tiles[container] = views = new List<WorkshopTileView>();
            while (views.Count < entries.Count)
            {
                WorkshopTileView view = Instantiate(tilePrefab, container);
                view.Clicked += OnTileClicked;
                views.Add(view);
            }
            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < entries.Count);
                if (i < entries.Count)
                    views[i].Bind(entries[i], UiWorkshopText.EntryName(state.Content, entries[i]), UiWorkshopText.EntryCount(state, entries[i]),
                        entries[i].Equals(selected), missing);
            }
        }

        // Zlecenie wybranej ikony; null, gdy tego się nie zamawia (schemat przedmiotu, brak części).
        private WorkshopOrder SelectedOrder()
        {
            if (selectedItem.Kind == WorkshopEntryKind.PartSchematic)
                return WorkshopOrder.ForPart(selectedItem.Id);
            bool craftable = selectedItem.Kind == WorkshopEntryKind.Item
                && WorkshopRules.HasRecipe(state, state.Content.FindEquipment(selectedItem.Id));
            return craftable ? draft.ToOrder(state) : null;
        }

        private void ShowOrder()
        {
            WorkshopOrder order = SelectedOrder();
            if (order == null)
                return;
            WorkshopBlockReason reason = WorkshopRules.BlockReason(state, order);
            bool chosen = order.SameAs(state.WorkshopOrder);
            details.ShowOrder(UiWorkshopText.OrderButton(state, order, chosen),
                message.Length > 0 ? message : UiWorkshopText.BlockReasonText(state, order, null, reason),
                !chosen && reason == WorkshopBlockReason.None);
        }

        private void OnTileClicked(WorkshopEntry entry)
        {
            Select(entry);
            Refresh();
        }

        // Część, która się nie zmieści, wraca na swoje miejsce, a okno mówi dlaczego.
        private void OnUpgradeAdded(string partId)
        {
            WorkshopBlockReason reason = draft.TryAdd(state, partId);
            message = UiWorkshopText.BlockReasonText(state, draft.ToOrder(state), partId, reason);
            Refresh();
        }

        private void OnUpgradeRemoved(int index)
        {
            draft.RemoveAt(index);
            message = "";
            Refresh();
        }

        private void OnReturnPartClicked()
        {
            draft.SwitchReturnPart(state);
            Refresh();
        }

        private void OnOrderClicked()
        {
            message = "";
            OrderRequested?.Invoke(SelectedOrder());
        }
    }
}
