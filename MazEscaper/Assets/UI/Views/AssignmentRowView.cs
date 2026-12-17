using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednego mieszkańca: imię ze statusami, cecha, wolne PA, przycisk racji "Je"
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
        [SerializeField] private TooltipTrigger nameTooltip;
        [SerializeField] private TooltipTrigger pointsTooltip;
        [SerializeField] private TooltipTrigger rationTooltip;
        [FormerlySerializedAs("eatFirstButton")]
        [SerializeField] private UnityEngine.UI.Button rationButton;
        [FormerlySerializedAs("eatFirstImage")]
        [SerializeField] private UnityEngine.UI.Image rationImage;
        [SerializeField] private UnityEngine.UI.Image background;

        private readonly List<AssignmentCellView> cells = new List<AssignmentCellView>();
        private int residentId;

        public event Action<int, string> AssignRequested;
        public event Action<int, string> RemoveRequested;
        public event Action<int> RationToggled;

        // Ustawia osobę raz. Komórki ustawia SetTargets (lista celów może się zmienić z dnia na dzień),
        // odświeżenie wartości robi Refresh (woła je panel).
        public void Setup(Resident resident)
        {
            residentId = resident.Id;
            residentName.text = resident.Name;
            // Cecha bywa null (mieszkaniec bez cechy).
            residentTrait.text = TraitText(resident.Trait);
            rationButton.onClick.AddListener(OnRationClicked);
        }

        // Jedna komórka na cel (AssignmentRules.TargetsToday). Kolumny dzielą wolne miejsce po równo
        // (jak nagłówki panelu), ale nie są węższe niż cellWidth.
        public void SetTargets(IReadOnlyList<string> targetIds, float cellWidth, float spacing)
        {
            foreach (var cell in cells)
                Destroy(cell.gameObject);
            cells.Clear();

            foreach (string targetId in targetIds)
                AddCell(targetId);

            var layout = container.GetComponent<UnityEngine.UI.LayoutElement>();
            float width = targetIds.Count * cellWidth + Math.Max(0, targetIds.Count - 1) * spacing;
            layout.preferredWidth = width;
            layout.minWidth = width;
            layout.flexibleWidth = 1f;
            foreach (var cell in cells)
            {
                var cellLayout = cell.GetComponent<UnityEngine.UI.LayoutElement>();
                cellLayout.minWidth = cellLayout.preferredWidth = cellWidth;
                cellLayout.flexibleWidth = 1f;
            }
        }

        // Wolne PA / dostępne PA dzisiaj (dostępne zmalają, gdy w Części 3 dojdą kary ze statusów).
        public void Refresh(GameState state)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            int available = resident != null ? AssignmentRules.AvailablePoints(state, resident) : 0;
            // Wolne PA to najważniejsza liczba wiersza (ile jeszcze można rozdać); zero wyciszone.
            int free = AssignmentRules.FreePoints(state, residentId);
            string freeText = $"{UiStyle.Key(free.ToString())}<size={UiStyle.SecondarySize}>/{available} PA</size>";
            freePoints.text = free == 0 ? UiText.Colored(UiColors.MutedHex, freeText) : freeText;
            if (resident != null)
            {
                string penalty = UiTooltips.PenaltyShort(state, resident);
                if (penalty.Length > 0)
                    freePoints.text += $"\n<size={UiStyle.SecondarySize}>{penalty}</size>";
                residentName.text = NameText(state, resident);
                nameTooltip.Text = UiTooltips.Resident(state, resident);
                pointsTooltip.Text = UiTooltips.Points(state, resident);
                rationTooltip.Text = UiTooltips.Ration(state, resident);
            }
            RefreshRation(state, resident);
            // Osoba na wyprawie: wiersz przygaszony (jak na planszy), bo dziś nie ma czego rozdzielać.
            background.color = ExpeditionRules.IsAwayToday(state, residentId) ? UiColors.RowDimmed : UiColors.Row;
            foreach (var cell in cells)
            {
                cell.Refresh(state);
            }
        }

        // Imię, a pod nim ikonki statusów z dniami (nazwy i skutki w podpowiedzi imienia) i w osobnej linii po ">" to,
        // co pewnie dojdzie albo zniknie dziś wieczorem przy obecnym planie. Szczegóły są w podpowiedzi.
        private static string NameText(GameState state, Resident resident)
        {
            var parts = new List<string>();
            foreach (ResidentStatus status in resident.Statuses)
            {
                parts.Add(UiText.StatusCompact(status));
            }
            var lines = new List<string> { resident.Name };
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (away != null)
                lines.Add(UiStyle.Secondary(UiExpeditionText.AwayLine(away)));
            if (parts.Count > 0)
                lines.Add($"<size={UiStyle.SecondarySize}>{string.Join(" ", parts)}</size>");
            string tonight = UiTooltips.TonightText(state, resident);
            if (tonight.Length > 0)
                lines.Add($"<size={UiStyle.SecondarySize}>{UiText.Colored(UiColors.MutedHex, ">")} {tonight}</size>");
            return string.Join("\n", lines);
        }

        // Nazwa cechy, a pod nią mniejszym drukiem jej efekt (cecha bez efektu: sama nazwa).
        private static string TraitText(TraitDefinition trait)
        {
            if (trait == null)
                return "-";
            string effects = UiText.TraitEffects(trait);
            return effects.Length == 0 ? trait.Name : $"{trait.Name}\n<size={UiStyle.SecondarySize}>{UiText.Bonus(effects)}</size>";
        }

        private void AddCell(string targetId)
        {
            var cell = Instantiate(cellPrefab, container);
            cell.Setup(residentId, targetId);
            cell.PlusClicked += OnCellPlusClicked;
            cell.MinusClicked += OnCellMinusClicked;
            cells.Add(cell);
        }

        // Bez niedoboru jedzą wszyscy: przycisk zapalony i nieaktywny. Przy niedoborze zapalony = zaznaczony,
        // a dodać można tylko w limicie jedzenia i wody.
        private void RefreshRation(GameState state, Resident resident)
        {
            bool shortage = RationRules.IsShortage(state);
            // Ekipa na wyprawie je własne zapasy: z magazynu nie je (szare "Je").
            bool away = ExpeditionRules.IsAwayToday(state, residentId);
            bool eats = !away && (!shortage || (resident != null && resident.RationReserved));
            // Bez niedoboru to nie decyzja (jedzą wszyscy): "Je" ledwo widoczne. Przy niedoborze wyraźne przełączniki.
            rationImage.color = !shortage ? Color.clear : eats ? UiColors.ToggleOn : UiColors.ToggleOff;
            rationButton.interactable = shortage && RationRules.CanToggleRation(state, residentId);
            TMP_Text rationLabel = rationButton.GetComponentInChildren<TMP_Text>(true);
            if (rationLabel != null)
                rationLabel.alpha = shortage && !away ? 1f : 0.35f;
        }

        private void OnRationClicked()
        {
            RationToggled?.Invoke(residentId);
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