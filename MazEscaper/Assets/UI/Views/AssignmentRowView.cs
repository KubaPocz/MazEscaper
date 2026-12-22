using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednego mieszkańca: imię ze statusami, cecha, wolne kości (tu się je bierze i tu się odkłada),
    /// miejsce na przerzut, przycisk racji "Je" i pola (po jednym na cel dnia).
    /// Kości wiersza to stała pula widoków: Refresh wkłada każdą do wolnych albo do pola jej celu.
    /// W czasie przeciągania kości pola pokazują podgląd (ShowDragPreview), po upuszczeniu wiersz zgłasza ruch.
    /// Wejście: mieszkaniec (Setup), lista celów (SetTargets), stan gry (Refresh).
    /// Zmienia: tylko własne UI, stanu gry nie.
    /// Używane przez: AssignmentPanelView.
    /// </summary>
    public class AssignmentRowView : MonoBehaviour
    {
        [SerializeField] private Transform container;
        [SerializeField] private AssignmentCellView cellPrefab;
        [SerializeField] private DieView diePrefab;
        [SerializeField] private TMP_Text residentName;
        [SerializeField] private TMP_Text residentTrait;
        [FormerlySerializedAs("freePoints")]
        [SerializeField] private TMP_Text dicePenalty;
        [SerializeField] private Transform tray;
        [SerializeField] private DieDropZone trayDropZone;
        [SerializeField] private UnityEngine.UI.Image trayBackground;
        [SerializeField] private DieDropZone rerollDropZone;
        [SerializeField] private UnityEngine.UI.Image rerollBackground;
        [SerializeField] private TMP_Text rerollLabel;
        [SerializeField] private TooltipTrigger rerollTooltip;
        [SerializeField] private TooltipTrigger nameTooltip;
        [FormerlySerializedAs("pointsTooltip")]
        [SerializeField] private TooltipTrigger diceTooltip;
        [SerializeField] private TooltipTrigger rationTooltip;
        [FormerlySerializedAs("eatFirstButton")]
        [SerializeField] private UnityEngine.UI.Button rationButton;
        [FormerlySerializedAs("eatFirstImage")]
        [SerializeField] private UnityEngine.UI.Image rationImage;
        [SerializeField] private UnityEngine.UI.Image background;

        private readonly List<AssignmentCellView> cells = new List<AssignmentCellView>();
        private readonly List<DieView> dice = new List<DieView>();
        private int residentId;
        private GameState lastState;

        public event Action<int, string> AssignRequested;
        /// <summary>Kość upuszczona na cel; cel null = odłożona do wolnych (zdjęcie z pola).</summary>
        public event Action<int, int, string> DieMoveRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;

        // Ustawia osobę raz. Pola ustawia SetTargets (lista celów może się zmienić z dnia na dzień),
        // odświeżenie wartości robi Refresh (woła je panel).
        public void Setup(Resident resident)
        {
            residentId = resident.Id;
            residentName.text = resident.Name;
            residentTrait.text = TraitText(resident);
            rationButton.onClick.AddListener(OnRationClicked);
            trayDropZone.Dropped += OnTrayDropped;
            rerollDropZone.Dropped += OnRerollDropped;
        }

        private void OnDestroy()
        {
            trayDropZone.Dropped -= OnTrayDropped;
            rerollDropZone.Dropped -= OnRerollDropped;
        }

        // Jedno pole na cel (AssignmentRules.TargetsToday). Kolumny dzielą wolne miejsce po równo
        // (jak nagłówki panelu), ale nie są węższe niż cellWidth.
        public void SetTargets(IReadOnlyList<string> targetIds, float cellWidth, float spacing)
        {
            // Kości leżące w starych polach wracają do wolnych, zanim pola znikną (Refresh rozłoży je od nowa).
            foreach (DieView die in dice)
                die.transform.SetParent(tray, false);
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

        public void Refresh(GameState state)
        {
            lastState = state;
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident != null)
            {
                dicePenalty.text = UiTooltips.PenaltyShort(state, resident);
                residentName.text = NameText(state, resident);
                nameTooltip.Text = UiTooltips.Resident(state, resident);
                diceTooltip.Text = UiTooltips.Dice(state, resident);
                rationTooltip.Text = UiTooltips.Ration(state, resident);
            }
            RefreshRation(state, resident);
            // Osoba na wyprawie: wiersz przygaszony (jak na planszy), bo dziś nie ma czego rozdzielać.
            bool away = ExpeditionRules.IsAwayToday(state, residentId);
            background.color = away ? UiColors.RowDimmed : UiColors.Row;
            foreach (var cell in cells)
                cell.Refresh(state);
            RefreshDice(state, resident);
            RefreshReroll(state, away);
            trayBackground.color = Color.clear;
        }

        // Każda kość trafia do pola swojego celu albo do wolnych; pokazuje oczka na tym celu (premia cechy tylko na jej stanowisku).
        private void RefreshDice(GameState state, Resident resident)
        {
            int count = resident != null ? DiceRules.Count(state, residentId) : 0;
            while (dice.Count < count)
                dice.Add(CreateDie());
            // W dzień wolny reszta kości przepada: leżą wyszarzone i nie dają się wziąć.
            bool dayOff = ActivityRules.IsDayOff(state, residentId);
            bool day = state.Phase == Phase.Day;
            for (int i = 0; i < dice.Count; i++)
            {
                DieView die = dice[i];
                die.gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                string target = state.Assignments.TargetOf(residentId, i);
                AssignmentCellView cell = target != null ? CellFor(target) : null;
                Transform parent = cell != null ? cell.DiceContainer : tray;
                if (!die.IsDragging)
                {
                    die.transform.SetParent(parent, false);
                    die.transform.SetAsLastSibling();
                }
                string valueTarget = target ?? AssignmentPlan.RestId;
                int shown = DiceRules.EffectiveValue(state, resident, i, valueTarget);
                int delta = shown - DiceRules.RawValue(state, residentId, i);
                die.Bind(residentId, i, shown, delta,
                    day && (target != null || !dayOff), dayOff && target == null);
            }
        }

        // Przerzut widać tylko u kogoś, kto go ma (np. Wypoczęty); kość przerzuca się, upuszczając ją tutaj.
        private void RefreshReroll(GameState state, bool away)
        {
            ResidentDice own = state.Dice.Of(residentId);
            int left = own != null && !away && state.Phase == Phase.Day ? own.RerollsLeft : 0;
            rerollDropZone.gameObject.SetActive(left > 0);
            rerollLabel.text = $"Przerzuc ({left})";
            rerollTooltip.Text = "Upusc tu wolna kosc, zeby rzucic nia jeszcze raz. Przerzutu nie da sie cofnac.";
            UiSkin.PaintSurface(rerollBackground, UiColors.ControlBorder, UiSkin.PillScale);
        }

        private DieView CreateDie()
        {
            DieView die = Instantiate(diePrefab, tray);
            die.DragStarted += OnDieDragStarted;
            die.DragEnded += OnDieDragEnded;
            die.Clicked += OnDieClicked;
            return die;
        }

        private AssignmentCellView CellFor(string targetId)
        {
            foreach (AssignmentCellView cell in cells)
            {
                if (cell.TargetId == targetId)
                    return cell;
            }
            return null;
        }

        private void OnDieDragStarted(DieView die)
        {
            if (lastState == null)
                return;
            foreach (AssignmentCellView cell in cells)
                cell.ShowDragPreview(lastState, die.DieIndex);
            if (lastState.Assignments.IsAssigned(residentId, die.DieIndex))
                UiSkin.PaintSurface(trayBackground, UiColors.DropTarget, UiSkin.RowScale);
            if (DiceRules.CanReroll(lastState, residentId, die.DieIndex))
                UiSkin.PaintSurface(rerollBackground, UiColors.DropTarget, UiSkin.PillScale);
        }

        // Po upuszczeniu panel zwykle odświeżył już wiersz; ponowne odświeżenie zdejmuje podgląd także po upuszczeniu obok.
        private void OnDieDragEnded(DieView die)
        {
            if (lastState != null)
                Refresh(lastState);
        }

        // Kliknięcie kości na polu zdejmuje ją (jak odłożenie do wolnych).
        private void OnDieClicked(DieView die)
        {
            if (lastState != null && lastState.Assignments.IsAssigned(residentId, die.DieIndex))
                DieMoveRequested?.Invoke(residentId, die.DieIndex, null);
        }

        private void OnTrayDropped(DieView die)
        {
            if (die.ResidentId == residentId && lastState != null && lastState.Assignments.IsAssigned(residentId, die.DieIndex))
                DieMoveRequested?.Invoke(residentId, die.DieIndex, null);
        }

        private void OnRerollDropped(DieView die)
        {
            if (die.ResidentId == residentId)
                RerollRequested?.Invoke(residentId, die.DieIndex);
        }

        private void OnCellDieDropped(DieView die, string targetId)
        {
            DieMoveRequested?.Invoke(residentId, die.DieIndex, targetId);
        }

        // Imię, a pod nim stres i ikonki statusów z dniami (nazwy i skutki w podpowiedzi imienia) i w osobnej linii po ">" to,
        // co pewnie dojdzie albo zniknie dziś wieczorem przy obecnym planie. Szczegóły są w podpowiedzi.
        private static string NameText(GameState state, Resident resident)
        {
            var parts = new List<string> { UiText.Stress(state.Config, resident.Stress) };
            foreach (ResidentStatus status in resident.Statuses)
            {
                parts.Add(UiText.StatusCompact(status));
            }
            var lines = new List<string> { resident.Name };
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (away != null)
                lines.Add(UiStyle.Secondary(UiExpeditionText.AwayLine(away)));
            lines.Add($"<size={UiStyle.SecondarySize}>{string.Join(" ", parts)}</size>");
            string tonight = UiTooltips.TonightText(state, resident);
            if (tonight.Length > 0)
                lines.Add($"<size={UiStyle.SecondarySize}>{UiText.Colored(UiColors.MutedHex, ">")} {tonight}</size>");
            return string.Join("\n", lines);
        }

        // Cecha osadowa z efektem, a pod nią wyciszona cecha labiryntowa (tu nie działa; opis w podpowiedzi imienia).
        private static string TraitText(Resident resident)
        {
            var lines = new List<string>();
            foreach (TraitDefinition trait in resident.Traits)
            {
                string effects = UiText.TraitEffects(trait);
                lines.Add(trait.Kind == TraitKind.Labyrinth ? UiStyle.Secondary(trait.Name) : trait.Name);
                if (effects.Length > 0)
                    lines.Add($"<size={UiStyle.SecondarySize}>{UiText.Bonus(effects)}</size>");
            }
            return lines.Count > 0 ? string.Join("\n", lines) : "-";
        }

        private void AddCell(string targetId)
        {
            var cell = Instantiate(cellPrefab, container);
            cell.Setup(residentId, targetId);
            cell.InsertClicked += OnCellInsertClicked;
            cell.DieDropped += OnCellDieDropped;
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

        private void OnCellInsertClicked(int residentId, string targetId)
        {
            AssignRequested?.Invoke(residentId, targetId);
        }
    }
}
