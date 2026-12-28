using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedno miejsce w ekipie: zdjęcie osoby, pod nim jej przedmiot i imię. Puste czeka na osobę z listy osadników.
    /// Świeci się, gdy trzymaną osobę albo przedmiot można tu upuścić.
    /// Zmienia: tylko własne UI; upuszczenia i kliknięcia zgłasza zdarzeniami. Używane przez: ExpeditionPlanView.
    /// </summary>
    public class CrewSlotView : MonoBehaviour
    {
        [SerializeField] private PersonDropZone personZone;
        [SerializeField] private ItemDropZone itemZone;
        [SerializeField] private LayoutElement personBox;
        [SerializeField] private LayoutElement itemBox;
        [SerializeField] private Image personFrame;
        [SerializeField] private GameObject emptyMark;
        [SerializeField] private PersonTokenView person;
        [SerializeField] private Image itemFrame;
        [SerializeField] private RectTransform itemsContainer;
        [SerializeField] private ItemTokenView itemPrefab;
        [SerializeField] private TMP_Text nameText;

        private ViewPool<ItemTokenView> items;

        /// <summary>Osoba na tym miejscu; null, gdy wolne.</summary>
        public int? ResidentId { get; private set; }

        /// <summary>Upuszczona osoba i ta, którą zastępuje (null: miejsce było wolne).</summary>
        public event Action<int, int?> PersonDropped;
        public event Action<int> PersonClicked;
        public event Action<int, int> ItemDropped;
        public event Action<ItemTokenView> ItemCreated;

        private void Awake()
        {
            personZone.Dropped += OnPersonDropped;
            itemZone.Dropped += OnItemDropped;
            person.Clicked += OnPersonClicked;
        }

        private void OnDestroy()
        {
            personZone.Dropped -= OnPersonDropped;
            itemZone.Dropped -= OnItemDropped;
            person.Clicked -= OnPersonClicked;
        }

        /// <summary>Szerokość miejsca; zdjęcie zostaje kwadratem.</summary>
        public void SetWidth(float width)
        {
            personBox.minWidth = personBox.preferredWidth = personBox.minHeight = personBox.preferredHeight = width;
            itemBox.minWidth = itemBox.preferredWidth = width;
        }

        public void ShowEmpty()
        {
            Show(null, new List<EquipmentItem>(), null, false);
        }

        public void ShowPerson(GameState state, Resident resident, List<EquipmentItem> carried, Func<EquipmentItem, string> itemTooltip, bool canEdit, bool canLeave)
        {
            person.Bind(resident.Id, UiPortraits.Of(state, resident.Id), canLeave);
            nameText.text = resident.Name;
            Show(resident.Id, carried, itemTooltip, canEdit);
        }

        private void Show(int? residentId, List<EquipmentItem> carried, Func<EquipmentItem, string> itemTooltip, bool canEdit)
        {
            ResidentId = residentId;
            bool filled = residentId.HasValue;
            person.gameObject.SetActive(filled);
            emptyMark.SetActive(!filled);
            nameText.gameObject.SetActive(filled);
            itemFrame.enabled = carried.Count == 0;
            items ??= new ViewPool<ItemTokenView>(itemPrefab, itemsContainer, token => ItemCreated?.Invoke(token));
            items.Show(carried, (token, item) => token.Bind(item, itemTooltip(item), canEdit));
            // Pusty pojemnik ViewPool chowa, a miejsce na przedmiot ma zostać widoczne.
            itemsContainer.gameObject.SetActive(true);
        }

        public void SetHighlight(bool forPerson, bool forItem)
        {
            personFrame.color = forPerson ? UiColors.Primary : UiColors.Muted;
            itemFrame.color = forItem ? UiColors.Primary : UiColors.Muted;
        }

        private void OnPersonDropped(PersonTokenView token)
        {
            PersonDropped?.Invoke(token.ResidentId, ResidentId);
        }

        private void OnItemDropped(ItemTokenView token)
        {
            if (ResidentId.HasValue)
                ItemDropped?.Invoke(token.ItemId, ResidentId.Value);
        }

        private void OnPersonClicked(PersonTokenView token)
        {
            PersonClicked?.Invoke(token.ResidentId);
        }
    }
}
