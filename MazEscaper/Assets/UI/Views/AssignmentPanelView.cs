using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: cały ekran przydziału kości: nagłówki celów (z sumą oczek i premią progu), wiersze mieszkańców, przycisk Cofnij.
    /// Wejście: stan gry (Render, wołany przez GameController po każdej komendzie i zmianie fazy).
    /// Zmienia: tylko własne UI; kliknięcia przekazuje zdarzeniami do kontrolera.
    /// Używane przez: GameController (lista widoków i zdarzenia).
    /// </summary>
    public class AssignmentPanelView : GameView
    {
        private const string RestLabel = "Odpoczynek";
        // Szerokość kolumny i odstęp: te same w komórkach wiersza i w nagłówkach, żeby kolumny się zgadzały.
        // Pole mieści 3 kości obok siebie; przy 5 kolumnach (2 stanowiska, Ognisko, Opieka, odpoczynek) kości się zawijają.
        private const float ColumnWidth = 96f;
        private const float ColumnSpacing = 6f;

        [SerializeField] private Transform rowContainer;
        [SerializeField] private AssignmentRowView assignmentRowPrefab;
        [SerializeField] private Transform labelContainer;
        [SerializeField] private TMP_Text labelPrefab;
        [SerializeField] public Button undoButton;
        [SerializeField] private TMP_Text rationInfo;

        private readonly List<AssignmentRowView> assignmentRows = new List<AssignmentRowView>();
        private readonly List<TMP_Text> labelTexts = new List<TMP_Text>();
        private readonly List<string> targets = new List<string>();

        public event Action<int, string> AssignRequested;
        public event Action<int, int, string> DieMoveRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;
        /// <summary>Kliknięty nagłówek Warsztatu: przedmiot, który ma powstać.</summary>
        public event Action<string> WorkshopItemRequested;

        public override void Render(GameState state)
        {
            bool rowsRebuilt = EnsureRows(state);
            EnsureColumns(state, rowsRebuilt);

            // Zawsze odświeżamy wiersze i nagłówki, nie tylko przy tworzeniu.
            foreach (var row in assignmentRows)
            {
                row.Refresh(state);
            }
            UpdateLabels(state);
            rationInfo.text = RationText(state);
        }

        // Podsumowanie racji: przy niedoborze dla ilu starczy i ilu zaznaczono, inaczej krótka informacja.
        private static string RationText(GameState state)
        {
            if (!RationRules.IsShortage(state))
                return "Racje: wszyscy dostana pelna dawke.";

            int count = state.ResidentCount;
            int fedFood = count - RationRules.Unfed(state, RationRules.AvailableFood(state), ResourceType.Food).Count;
            int fedWater = count - RationRules.Unfed(state, RationRules.AvailableWater(state), ResourceType.Water).Count;
            return $"<color={UiColors.DangerHex}>Niedobor:</color> {UiText.Resource(ResourceType.Food, "jedzenia")} starczy dla {fedFood} z {count}, "
                + $"{UiText.Resource(ResourceType.Water, "wody")} dla {fedWater} z {count}. "
                + $"Zaznacz \"Je\" przy tych, ktorzy maja dostac pelna dawke (zaznaczono {RationRules.ReservedCount(state)}). "
                + "Reszta je wg kolejnosci listy.";
        }

        // Wiersze powstają raz (albo od nowa, gdy zmieni się liczba mieszkańców). Zwraca, czy powstały od nowa.
        private bool EnsureRows(GameState state)
        {
            if (assignmentRows.Count == state.ResidentCount)
            {
                return false;
            }

            foreach (var row in assignmentRows)
            {
                Destroy(row.gameObject);
            }
            assignmentRows.Clear();

            foreach (Resident resident in state.Residents)
            {
                var row = Instantiate(assignmentRowPrefab, rowContainer);
                row.AssignRequested += OnRowAssignRequested;
                row.DieMoveRequested += OnRowDieMoveRequested;
                row.RerollRequested += OnRowRerollRequested;
                row.RationToggled += OnRowRationToggled;
                row.Setup(resident);
                assignmentRows.Add(row);
            }
            return true;
        }

        // Kolumny (komórki w wierszach i nagłówki) odpowiadają celom na dziś; przebudowa tylko przy zmianie listy,
        // np. gdy przy Mroźnej nocy dochodzi Ognisko.
        private void EnsureColumns(GameState state, bool force)
        {
            List<string> today = AssignmentRules.TargetsToday(state);
            if (!force && SameTargets(today))
                return;
            targets.Clear();
            targets.AddRange(today);

            foreach (var row in assignmentRows)
                row.SetTargets(targets, ColumnWidth, ColumnSpacing);

            foreach (var label in labelTexts)
                Destroy(label.gameObject);
            labelTexts.Clear();
            foreach (string unused in targets)
            {
                TMP_Text label = Instantiate(labelPrefab, labelContainer);
                LayoutElement layout = label.GetComponent<LayoutElement>();
                if (layout != null)
                {
                    layout.preferredWidth = layout.minWidth = ColumnWidth;
                    layout.flexibleWidth = 1f;
                }
                labelTexts.Add(label);
            }
        }

        private bool SameTargets(List<string> today)
        {
            if (today.Count != targets.Count)
                return false;
            for (int i = 0; i < today.Count; i++)
            {
                if (today[i] != targets[i])
                    return false;
            }
            return true;
        }

        private void UpdateLabels(GameState state)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                string targetId = targets[i];
                PositionDefinition position = state.Content.FindPosition(targetId);
                ActionDefinition action = position == null ? state.Content.FindAction(targetId) : null;
                var bar = labelTexts[i].GetComponentInChildren<StationYieldBarView>(true);
                if (bar != null)
                    bar.Hide();
                if (position != null)
                {
                    StationYield station = ProductionRules.Station(state, position.Id);
                    labelTexts[i].text = $"{position.Name} {state.Assignments.DiceOn(position.Id)}/{position.DiceLimitPerDay}"
                        + $"\n<size=16>{UiText.StationText(station)}</size>"
                        + $"\n<size=14>{UiText.Colored(UiColors.MutedHex, UiText.NextThresholdText(station))}</size>"
                        + RiskLine(state, position);
                    if (bar != null)
                        bar.Show(state.Config, station);
                    SetTooltip(labelTexts[i], UiTooltips.PositionHeader(state, position));
                }
                else if (action != null)
                {
                    string need = action.MinDieValue > 1 ? $"kosc {action.MinDieValue}+" : "dowolna kosc";
                    string cost = action.Kind == ActionKind.Care
                        ? $"{need} · {CareRules.Patients(state).Count} rannych"
                        : action.CostPerDie > 0 ? $"{need} · -{UiText.Amount(action.CostPerDie, action.CostResource)}"
                        : $"{need} · {UiText.StressDelta(-action.StressRelief)}";
                    labelTexts[i].text = $"{action.Name} {state.Assignments.DiceOn(action.Id)}/{ActionRules.DiceLimit(state, action)}"
                        + $"\n<size=15>{cost}</size>";
                    if (action.Kind == ActionKind.Workshop)
                        ShowWorkshopItem(state, labelTexts[i]);
                    SetTooltip(labelTexts[i], UiTooltips.ActionHeader(state, action));
                }
                else
                {
                    labelTexts[i].text = $"{RestLabel}\n<size=13>{UiText.Colored(UiColors.MutedHex, "caly dzien wolny")}</size>";
                    SetTooltip(labelTexts[i], UiTooltips.RestHeader(state));
                }
            }
        }

        // Trzecia linia nagłówka Warsztatu: co powstanie; kliknięcie wybiera następny przedmiot.
        private void ShowWorkshopItem(GameState state, TMP_Text label)
        {
            EquipmentDefinition item = EquipmentRules.WorkshopItem(state);
            label.text += $"\n<size=15>{UiText.Colored(UiColors.PrimaryHex, $"<b>{item.Name}</b> >")}</size>";
            var button = label.GetComponent<Button>();
            if (button == null)
                button = label.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            string next = NextItem(state.Content.Equipment, item);
            button.onClick.AddListener(() => WorkshopItemRequested?.Invoke(next));
        }

        private static string NextItem(IReadOnlyList<EquipmentDefinition> items, EquipmentDefinition current)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == current)
                    return items[(i + 1) % items.Count].Id;
            }
            return current.Id;
        }

        // Ryzyko w osobnej linii (linie nagłówka: nazwa, dzisiejszy plon, następny próg, ryzyko).
        private static string RiskLine(GameState state, PositionDefinition position)
        {
            string risk = UiTooltips.PositionRiskShort(state, position);
            return risk.Length > 0 ? $"\n<size=14>{risk}</size>" : "";
        }

        private static void SetTooltip(TMP_Text label, string text)
        {
            TooltipTrigger trigger = label.GetComponent<TooltipTrigger>();
            if (trigger != null)
                trigger.Text = text;
        }

        private void OnRowAssignRequested(int residentId, string targetId)
        {
            AssignRequested?.Invoke(residentId, targetId);
        }

        private void OnRowDieMoveRequested(int residentId, int dieIndex, string targetId)
        {
            DieMoveRequested?.Invoke(residentId, dieIndex, targetId);
        }

        private void OnRowRerollRequested(int residentId, int dieIndex)
        {
            RerollRequested?.Invoke(residentId, dieIndex);
        }

        private void OnRowRationToggled(int residentId)
        {
            RationToggled?.Invoke(residentId);
        }
    }
}