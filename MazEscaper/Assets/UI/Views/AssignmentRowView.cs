using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednego mieszkańca: imię, cecha, wolne PA i komórki (po jednej na stanowisko + odpoczynek).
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

        private readonly List<AssignmentCellView> cells = new List<AssignmentCellView>();
        private int residentId;

        public event Action<int, string> AssignRequested;
        public event Action<int, string> RemoveRequested;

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
        }

        // Wolne PA / dostępne PA dzisiaj (dostępne zmalają, gdy w Części 3 dojdą kary ze statusów).
        public void Refresh(GameState state)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            int available = resident != null ? AssignmentRules.AvailablePoints(state, resident) : 0;
            freePoints.text = $"PA: {AssignmentRules.FreePoints(state, residentId)}/{available}";
            foreach (var cell in cells)
            {
                cell.Refresh(state);
            }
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