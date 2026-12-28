using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: prawa strona okna Warsztatu: opis tego, co wybrano, a dla przedmiotu, który da się zrobić, także miejsca na ulepszenia
    /// i pasujące części do przeciągnięcia. Na dole przycisk zlecenia.
    /// Zmienia: tylko własne UI; każdą decyzję gracza oddaje zdarzeniem. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopDetailsView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text upgradesTitle;
        [SerializeField] private RectTransform slotsContainer;
        [SerializeField] private UpgradeSlotView slotPrefab;
        [SerializeField] private RectTransform partsContainer;
        [SerializeField] private PartTokenView partPrefab;
        [SerializeField] private Button returnPartButton;
        [SerializeField] private TMP_Text returnPartLabel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button orderButton;
        [SerializeField] private TMP_Text orderLabel;

        private readonly List<UpgradeSlotView> slots = new List<UpgradeSlotView>();
        private readonly List<PartTokenView> parts = new List<PartTokenView>();

        public event Action<string> UpgradeAdded;
        public event Action<int> UpgradeRemoved;
        public event Action ReturnPartClicked;
        public event Action OrderClicked;
        public event Action DragEnded;

        private void Awake()
        {
            returnPartButton.onClick.AddListener(() => ReturnPartClicked?.Invoke());
            orderButton.onClick.AddListener(() => OrderClicked?.Invoke());
        }

        // Opis wybranej ikony; ulepszenia i zlecenie dokładają ShowUpgrades i ShowOrder.
        public void ShowText(string iconId, string title, string body)
        {
            icon.gameObject.SetActive(iconId != null);
            if (iconId != null)
                icon.sprite = UiItemIcons.Get(iconId);
            titleText.text = title;
            bodyText.text = body;
            HideUpgrades();
            messageText.text = "";
            orderButton.gameObject.SetActive(false);
        }

        public void ShowUpgrades(GameState state, WorkshopDraft draft)
        {
            EquipmentDefinition item = state.Content.FindEquipment(draft.EquipmentId);
            upgradesTitle.gameObject.SetActive(true);
            upgradesTitle.text = UiWorkshopText.UpgradesTitle(state, item);
            ShowSlots(state, draft);
            ShowParts(state, draft, item);
            string returned = draft.ToOrder(state).ReturnPartId;
            returnPartButton.gameObject.SetActive(returned != null);
            if (returned != null)
                returnPartLabel.text = UiWorkshopText.ReturnPart(state, returned);
        }

        public void ShowOrder(string label, string message, bool available)
        {
            orderButton.gameObject.SetActive(true);
            orderButton.interactable = available;
            orderLabel.text = label;
            messageText.text = message;
        }

        private void HideUpgrades()
        {
            upgradesTitle.gameObject.SetActive(false);
            returnPartButton.gameObject.SetActive(false);
            foreach (UpgradeSlotView slot in slots)
                slot.gameObject.SetActive(false);
            partsContainer.gameObject.SetActive(false);
        }

        private void ShowSlots(GameState state, WorkshopDraft draft)
        {
            int count = draft.SlotCount(state);
            while (slots.Count < count)
                slots.Add(CreateSlot());
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                bool filled = i < draft.Upgrades.Count;
                slots[i].Show(i, filled ? UiWorkshopText.FilledSlot(state, draft.Upgrades[i]) : UiWorkshopText.EmptySlot, filled);
            }
        }

        private void ShowParts(GameState state, WorkshopDraft draft, EquipmentDefinition item)
        {
            partsContainer.gameObject.SetActive(true);
            while (parts.Count < item.UpgradePartIds.Count)
                parts.Add(CreatePart());
            for (int i = 0; i < parts.Count; i++)
            {
                bool used = i < item.UpgradePartIds.Count;
                parts[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                string id = item.UpgradePartIds[i];
                parts[i].Bind(id, UiWorkshopText.UpgradeTooltip(state, id), Math.Max(0, draft.Spare(state, id)),
                    draft.BlockReason(state, id) == WorkshopBlockReason.None);
            }
        }

        private UpgradeSlotView CreateSlot()
        {
            UpgradeSlotView view = Instantiate(slotPrefab, slotsContainer);
            view.PartDropped += part => UpgradeAdded?.Invoke(part.PartId);
            view.RemoveClicked += index => UpgradeRemoved?.Invoke(index);
            return view;
        }

        private PartTokenView CreatePart()
        {
            PartTokenView view = Instantiate(partPrefab, partsContainer);
            view.DragStarted += OnPartDragStarted;
            view.DragEnded += part => DragEnded?.Invoke();
            view.Clicked += part => UpgradeAdded?.Invoke(part.PartId);
            return view;
        }

        private void OnPartDragStarted(PartTokenView part)
        {
            if (!part.Fits)
                return;
            foreach (UpgradeSlotView slot in slots)
                slot.ShowDropTarget();
        }
    }
}
