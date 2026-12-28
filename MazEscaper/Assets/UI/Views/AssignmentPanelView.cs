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
        // To najmniejsza szerokość: kolumny dzielą się całym miejscem, a w zwykły dzień jest ich 6-7. Tyle mieści się ich 10
        // (cztery stanowiska, Ognisko, Opieka, Rozmowa, Warsztat, Budowa i odpoczynek); kości zawijają się wtedy w polu.
        private const float ColumnWidth = 70f;
        private const float ColumnSpacing = 6f;
        private const int ColumnsWithInlineCount = 6;
        // Zapas na zaokrąglenia czcionki: nazwa równa kolumnie co do piksela potrafi się jeszcze złamać.
        private const float TitleFill = 0.93f;
        private const float TitleSize = 18f;
        private const float TitleSizeCompact = 15f;
        // Plon stanowiska w nagłówku; mniejszy, gdy kolumn jest dużo, żeby nazwa surowca nie łamała się w środku.
        private const int YieldSize = 16;
        private const int YieldSizeCompact = 13;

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
        /// <summary>Kliknięty nagłówek Warsztatu: gracz chce wybrać, co ma powstać.</summary>
        public event Action WorkshopRequested;
        /// <summary>Kliknięty nagłówek Budowy: gracz chce zobaczyć ulepszenia osady.</summary>
        public event Action UpgradesRequested;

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
            // Rozmiar nazw zależy od szerokości kolumn, więc układ musi być policzony przed UpdateLabels.
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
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
                    labelTexts[i].text = ColumnTitle(i, position.Name, $"{state.Assignments.DiceOn(position.Id)}/{position.DiceLimitPerDay}")
                        + $"\n<size={(targets.Count <= ColumnsWithInlineCount ? YieldSize : YieldSizeCompact)}>{UiText.StationText(station)}</size>"
                        + $"\n<size=14>{UiText.Colored(UiColors.MutedHex, UiText.NextThresholdText(station))}</size>"
                        + RiskLine(state, position);
                    if (bar != null)
                        bar.Show(state.Config, station);
                    SetTooltip(labelTexts[i], UiTooltips.PositionHeader(state, position));
                }
                else if (action != null)
                {
                    string need = action.MinDieValue > 1 ? $"kosc {action.MinDieValue}+" : "dowolna kosc";
                    string cost = action.Kind == ActionKind.Workshop ? "caly dzien"
                        : action.Kind == ActionKind.Build ? need
                        : action.Kind == ActionKind.Care
                        ? $"{need} · {CareRules.Patients(state).Count} rannych"
                        : action.CostPerDie > 0 ? $"{need} · -{UiText.Amount(action.CostPerDie, action.CostResource)}"
                        : $"{need} · {UiText.StressDelta(-action.StressRelief)}";
                    // Budowa trwa wiele dni, więc licznik obejmuje też kości z poprzednich.
                    string count = action.Kind == ActionKind.Build ? UiSettlementUpgradeText.Progress(state)
                        : $"{state.Assignments.DiceOn(action.Id)}/{ActionRules.DiceLimit(state, action)}";
                    labelTexts[i].text = ColumnTitle(i, action.Name, count)
                        + $"\n<size=15>{cost}</size>";
                    if (action.Kind == ActionKind.Workshop)
                        ShowWindowLink(labelTexts[i], UiWorkshopText.OrderLine(state), () => WorkshopRequested?.Invoke());
                    if (action.Kind == ActionKind.Build && state.Construction != null)
                        ShowWindowLink(labelTexts[i], $"{SettlementUpgradeRules.InProgress(state).Name} >", () => UpgradesRequested?.Invoke());
                    SetTooltip(labelTexts[i], UiTooltips.ActionHeader(state, action));
                }
                else
                {
                    labelTexts[i].text = ColumnTitle(i, RestLabel, "") + $"\n<size=13>{UiText.Colored(UiColors.MutedHex, "caly dzien wolny")}</size>";
                    SetTooltip(labelTexts[i], UiTooltips.RestHeader(state));
                }
            }
        }

        // Nazwa kolumny i liczba kości: w jednej linii, a gdy kolumn jest dużo, licznik pod nazwą. Wszystkie nazwy mają ten sam
        // rozmiar; mniejsza jest tylko ta, która nie zmieściłaby się w kolumnie (Kamieniolom).
        private string ColumnTitle(int column, string name, string count)
        {
            bool inline = targets.Count <= ColumnsWithInlineCount;
            string title = inline && count.Length > 0 ? $"{name} {count}" : name;
            float size = inline ? TitleSize : TitleSizeCompact;
            float width = labelTexts[column].rectTransform.rect.width;
            if (width > 0f)
                size = FittingSize(labelTexts[column], title, size, width);
            return $"<size={size}><nobr>{title}</nobr></size>" + (inline || count.Length == 0 ? "" : $"\n<size={size}>{count}</size>");
        }

        // Największy rozmiar (najwyżej size), przy którym nazwa mieści się w kolumnie w jednej linii.
        private static float FittingSize(TMP_Text label, string title, float size, float width)
        {
            float needed = label.GetPreferredValues($"<size={size}><nobr>{title}</nobr></size>", float.PositiveInfinity, float.PositiveInfinity).x;
            float room = width * TitleFill;
            return needed <= room ? size : Mathf.Floor(size * room / needed);
        }

        // Trzecia linia nagłówka Warsztatu i Budowy: co powstaje; kliknięcie otwiera okno, w którym się to wybiera.
        private static void ShowWindowLink(TMP_Text label, string link, UnityEngine.Events.UnityAction open)
        {
            label.text += $"\n<size=15>{UiText.Colored(UiColors.PrimaryHex, $"<b>{link}</b>")}</size>";
            var button = label.GetComponent<Button>();
            if (button == null)
                button = label.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(open);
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