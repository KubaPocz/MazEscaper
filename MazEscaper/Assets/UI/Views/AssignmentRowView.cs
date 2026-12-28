using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednego mieszkańca: kafelek osoby (zdjęcie, imię, cecha, stres, statusy), wolne kości (tu się je bierze
    /// i tu się odkłada), miejsce na przerzut, przycisk racji "Je" przy niedoborze i pola (po jednym na kolumnę).
    /// Kości wiersza to stała pula widoków: Refresh wkłada każdą do wolnych, do pola jej celu albo na kartę panelu "Dzis w osadzie".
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
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text residentName;
        [SerializeField] private TMP_Text residentTrait;
        [SerializeField] private TMP_Text condition;
        [SerializeField] private TMP_Text noDice;
        [SerializeField] private Transform tray;
        [SerializeField] private DieDropZone trayDropZone;
        [SerializeField] private UnityEngine.UI.Image trayBackground;
        [SerializeField] private DieDropZone rerollDropZone;
        [SerializeField] private UnityEngine.UI.Image rerollBackground;
        [SerializeField] private TMP_Text rerollLabel;
        [SerializeField] private TooltipTrigger rerollTooltip;
        [SerializeField] private TooltipTrigger nameTooltip;
        [SerializeField] private TooltipTrigger diceTooltip;
        [SerializeField] private TooltipTrigger rationTooltip;
        [SerializeField] private UnityEngine.UI.Button personButton;
        [SerializeField] private UnityEngine.UI.Button rationButton;
        [SerializeField] private UnityEngine.UI.Image rationImage;
        [SerializeField] private UnityEngine.UI.Image background;

        private readonly List<AssignmentCellView> cells = new List<AssignmentCellView>();
        private readonly List<DieView> dice = new List<DieView>();
        private int residentId;
        private GameState lastState;
        private Func<string, IDicePlace> findCard;

        public event Action<int, string> AssignRequested;
        /// <summary>Kość upuszczona na cel; cel null = odłożona do wolnych (zdjęcie z pola).</summary>
        public event Action<int, int, string> DieMoveRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;
        public event Action<int> PersonClicked;
        /// <summary>Gracz podniósł albo puścił kość tego wiersza (karty panelu pokazują podgląd).</summary>
        public event Action<DieView> DieDragStarted;
        public event Action DieDragEnded;

        // Ustawia osobę raz. Pola ustawia SetTargets (lista celów może się zmienić z dnia na dzień),
        // odświeżenie wartości robi Refresh (woła je panel). findCard: karta panelu dla celu, którego nie ma w tabeli.
        public void Setup(Resident resident, Func<string, IDicePlace> findCard)
        {
            this.findCard = findCard;
            residentId = resident.Id;
            residentName.text = resident.Name;
            residentTrait.text = TraitText(resident);
            rationButton.onClick.AddListener(OnRationClicked);
            personButton.onClick.AddListener(() => PersonClicked?.Invoke(residentId));
            trayDropZone.Dropped += OnTrayDropped;
            rerollDropZone.Dropped += OnRerollDropped;
        }

        private void OnDestroy()
        {
            trayDropZone.Dropped -= OnTrayDropped;
            rerollDropZone.Dropped -= OnRerollDropped;
        }

        // Jedno pole na kolumnę tabeli. Kolumny dzielą wolne miejsce po równo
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
                condition.text = ConditionText(state, resident);
                nameTooltip.Text = UiTooltips.Resident(state, resident);
                diceTooltip.Text = UiTooltips.Dice(state, resident);
                rationTooltip.Text = UiTooltips.Ration(state, resident);
            }
            RefreshRation(state, resident);
            // Osoba na wyprawie: wiersz przygaszony (jak na planszy), bo dziś nie ma czego rozdzielać.
            bool away = ExpeditionRules.IsAwayToday(state, residentId);
            background.color = away ? UiColors.RowDimmed : UiColors.Row;
            portrait.Show(UiPortraits.Of(state, residentId), away);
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
                IDicePlace place = target != null ? PlaceOf(target) : null;
                Transform parent = place != null ? place.DiceContainer : tray;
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
            noDice.gameObject.SetActive(state.Phase == Phase.Day && tray.childCount == CountInactive(tray));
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

        private static int CountInactive(Transform parent)
        {
            int count = 0;
            foreach (Transform child in parent)
                count += child.gameObject.activeSelf ? 0 : 1;
            return count;
        }

        private IDicePlace PlaceOf(string targetId)
        {
            foreach (AssignmentCellView cell in cells)
            {
                if (cell.TargetId == targetId)
                    return cell;
            }
            return findCard(targetId);
        }

        private void OnDieDragStarted(DieView die)
        {
            if (lastState == null)
                return;
            foreach (AssignmentCellView cell in cells)
                cell.ShowDragPreview(lastState, residentId, die.DieIndex);
            if (lastState.Assignments.IsAssigned(residentId, die.DieIndex))
                UiSkin.PaintSurface(trayBackground, UiColors.DropTarget, UiSkin.RowScale);
            if (DiceRules.CanReroll(lastState, residentId, die.DieIndex))
                UiSkin.PaintSurface(rerollBackground, UiColors.DropTarget, UiSkin.PillScale);
            DieDragStarted?.Invoke(die);
        }

        // Po upuszczeniu panel zwykle odświeżył już wiersz; ponowne odświeżenie zdejmuje podgląd także po upuszczeniu obok.
        private void OnDieDragEnded(DieView die)
        {
            if (lastState != null)
                Refresh(lastState);
            DieDragEnded?.Invoke();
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

        // Pod imieniem: stres (od progu ze stratą oczek) i ikonki statusów z dniami; na wyprawie zamiast tego, gdzie jest.
        // Nazwy, skutki i to, co stanie się wieczorem, są w podpowiedzi kafelka.
        private static string ConditionText(GameState state, Resident resident)
        {
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (away != null)
                return UiText.Colored(UiColors.MutedHex, UiExpeditionText.AwayLine(state, away));
            var parts = new List<string> { UiText.StressCompact(state.Config, resident.Stress) };
            int penalty = StressRules.PipPenalty(state.Config, resident);
            if (penalty > 0)
                parts.Add(UiText.Colored(UiColors.WarningHex, $"-{penalty} oczko"));
            foreach (ResidentStatus status in resident.Statuses)
                parts.Add(UiText.StatusCompact(status));
            return string.Join(" ", parts);
        }

        // Cecha osadowa; ktoś z samą labiryntową ma ją wyciszoną, bo w osadzie nie działa.
        private static string TraitText(Resident resident)
        {
            foreach (TraitDefinition trait in resident.Traits)
            {
                if (trait.Kind != TraitKind.Labyrinth)
                    return trait.Name;
            }
            return resident.Traits.Count > 0 ? UiText.Colored(UiColors.MutedHex, resident.Traits[0].Name) : "";
        }

        private void AddCell(string targetId)
        {
            var cell = Instantiate(cellPrefab, container);
            cell.Setup(residentId, targetId);
            cell.InsertClicked += OnCellInsertClicked;
            cell.DieDropped += OnCellDieDropped;
            cells.Add(cell);
        }

        // Racje to decyzja tylko przy niedoborze, więc przycisk pojawia się dopiero wtedy. Dodać można w limicie jedzenia i wody;
        // ekipa na wyprawie je własne zapasy.
        private void RefreshRation(GameState state, Resident resident)
        {
            bool visible = resident != null && state.Phase == Phase.Day && RationRules.IsShortage(state) && !ExpeditionRules.IsAwayToday(state, residentId);
            rationButton.gameObject.SetActive(visible);
            if (!visible)
                return;
            rationImage.color = resident.RationReserved ? UiColors.ToggleOn : UiColors.ToggleOff;
            rationButton.interactable = RationRules.CanToggleRation(state, residentId);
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
