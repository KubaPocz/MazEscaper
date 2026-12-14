using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednego mieszkańca: imię ze statusami, cecha, wolne PA, przycisk "je pierwszy"
    /// i komórki (po jednej na stanowisko + odpoczynek).
    /// Wejście: stan gry i mieszkaniec (Setup), stan gry (Refresh).
    /// Zmienia: tylko własne UI, stanu gry nie.
    /// Używane przez: AssignmentPanelView.
    /// </summary>
    public class AssignmentRowView : MonoBehaviour
    {
        [SerializeField] private Transform container;
        [SerializeField] private AssignmentCellView cellPrefab;
        [SerializeField] private TMP_Text residentName;
        [SerializeField] private TMP_Text residentTrait;
        [SerializeField] private TMP_Text freePoints;
        [SerializeField] private UnityEngine.UI.Button eatFirstButton;
        [SerializeField] private UnityEngine.UI.Image eatFirstImage;

        private readonly List<AssignmentCellView> cells = new List<AssignmentCellView>();
        private int residentId;

        public event Action<int, string> AssignRequested;
        public event Action<int, string> RemoveRequested;
        public event Action<int> EatFirstToggled;

        // Tworzy komórki raz. Odświeżenie wartości robi Refresh (woła je panel).
        public void Setup(GameState state, Resident resident)
        {
            residentId = resident.Id;
            residentName.text = resident.Name;
            // Cecha bywa null (mieszkaniec bez cechy).
            residentTrait.text = TraitText(resident.Trait);

            foreach (var position in state.Content.Positions)
            {
                AddCell(position.Id);
            }
            // TODO: id odpoczynku z danych, nie z kodu
            AddCell(AssignmentPlan.RestId);
            eatFirstButton.onClick.AddListener(OnEatFirstClicked);
        }

        // Wolne PA / dostępne PA dzisiaj (dostępne zmalają, gdy w Części 3 dojdą kary ze statusów).
        public void Refresh(GameState state)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            int available = resident != null ? AssignmentRules.AvailablePoints(state, resident) : 0;
            freePoints.text = $"PA: {AssignmentRules.FreePoints(state, residentId)}/{available}";
            if (resident != null)
            {
                residentName.text = NameText(state, resident);
                eatFirstImage.color = resident.EatsFirst ? UiColors.ToggleOn : UiColors.ToggleOff;
            }
            eatFirstButton.interactable = RationRules.CanToggleEatFirst(state, residentId);
            foreach (var cell in cells)
            {
                cell.Refresh(state);
            }
        }

        // Imię, a pod nim mniejszym drukiem statusy (np. "Glod, Oparzenie 2d, Wprawa: Uprawa").
        private static string NameText(GameState state, Resident resident)
        {
            if (resident.Statuses.Count == 0)
                return resident.Name;
            var parts = new List<string>();
            foreach (ResidentStatus status in resident.Statuses)
            {
                string color = status.Definition.IsNegative ? UiColors.NegativeStatusHex : UiColors.PositiveStatusHex;
                parts.Add($"<color={color}>{UiText.StatusLabel(state, status)}</color>");
            }
            return $"{resident.Name}\n<size=15>{string.Join(", ", parts)}</size>";
        }

        // Nazwa cechy, a pod nią mniejszym drukiem jej efekt (cecha bez efektu: sama nazwa).
        private static string TraitText(TraitDefinition trait)
        {
            if (trait == null)
                return "-";
            string effects = UiText.TraitEffects(trait);
            return effects.Length == 0 ? trait.Name : $"{trait.Name}\n<size=16>{effects}</size>";
        }

        private void AddCell(string targetId)
        {
            var cell = Instantiate(cellPrefab, container);
            cell.Setup(residentId, targetId);
            cell.PlusClicked += OnCellPlusClicked;
            cell.MinusClicked += OnCellMinusClicked;
            cells.Add(cell);
        }

        private void OnEatFirstClicked()
        {
            EatFirstToggled?.Invoke(residentId);
        }

        private void OnCellPlusClicked(int residentId, string targetId)
        {
            AssignRequested?.Invoke(residentId, targetId);
        }

        private void OnCellMinusClicked(int residentId, string targetId)
        {
            RemoveRequested?.Invoke(residentId, targetId);
        }
    }
}