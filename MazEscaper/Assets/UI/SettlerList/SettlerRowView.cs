using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: wiersz jednej osoby na liście z boku ekranu: zdjęcie, imię, pasek stresu, ikonki statusów i kości.
    /// Przerzut i racja pojawiają się pod kośćmi tylko wtedy, gdy można ich użyć. Nazwy i skutki pokazuje klawisz szczegółów (DetailsOnly).
    /// Położona kość upuszczona na wiersz wraca do wolnych, a osoba z układanej ekipy na listę. Zdjęcie można przeciągnąć do ekipy.
    /// Wejście: Show (treść z SettlerRowBuilder). Zmienia: tylko własne UI; chęci gracza zgłasza zdarzeniami.
    /// Używane przez: SettlerListView.
    /// </summary>
    public class SettlerRowView : MonoBehaviour
    {
        [SerializeField] private DieDropZone rowZone;
        [SerializeField] private Image rowBackground;
        [SerializeField] private Image rowFill;
        [SerializeField] private Button personButton;
        [SerializeField] private TooltipTrigger personTooltip;
        [SerializeField] private PersonTokenView person;
        [SerializeField] private PersonDropZone personZone;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private StressBarView stressBar;
        [SerializeField] private TMP_Text statusesText;
        [SerializeField] private RectTransform diceContainer;
        [SerializeField] private TooltipTrigger diceTooltip;
        [SerializeField] private DieSlotView slotPrefab;
        [SerializeField] private GameObject chips;
        [SerializeField] private DieDropZone rerollZone;
        [SerializeField] private Image rerollBackground;
        [SerializeField] private TMP_Text rerollText;
        [SerializeField] private TooltipTrigger rerollTooltip;
        [SerializeField] private Button rationButton;
        [SerializeField] private Image rationBackground;
        [SerializeField] private TooltipTrigger rationTooltip;
        [SerializeField] private GameObject awayBlock;
        [SerializeField] private GameObject awayIcon;
        [SerializeField] private TMP_Text awayText;
        [SerializeField] private TMP_Text detailsText;

        private ViewPool<DieSlotView> slots;
        private SettlerRow row;
        private int residentId;
        private bool selected;

        public int ResidentId => residentId;
        /// <summary>Miejsce kości na ekranie; null, gdy osoba nie ma żadnej do położenia.</summary>
        public Rect? FreeDiceArea => row != null && row.Dice.Exists(die => die.Draggable && !die.IsPlaced) ? slots.Area() : null;

        public event Action<int> PersonClicked;
        /// <summary>Osoba z układanej ekipy odłożona z powrotem na listę.</summary>
        public event Action<int> PersonReturned;
        /// <summary>Osoba i kość, którą gracz zabiera z miejsca pracy.</summary>
        public event Action<int, int> TakeBackRequested;
        public event Action<int, int> RerollRequested;
        public event Action<int> RationToggled;

        private void Awake()
        {
            personButton.onClick.AddListener(() => PersonClicked?.Invoke(residentId));
            rationButton.onClick.AddListener(() => RationToggled?.Invoke(residentId));
            person.Clicked += OnPersonClicked;
            personZone.Dropped += OnPersonDropped;
            rowZone.Dropped += OnRowDropped;
            rerollZone.Dropped += OnRerollDropped;
            rerollTooltip.Text = "Upuść tu wolną kość, żeby rzucić nią jeszcze raz. Przerzutu nie da się cofnąć.";
        }

        private void OnEnable()
        {
            DieDrag.Changed += ShowDrag;
        }

        private void OnDisable()
        {
            DieDrag.Changed -= ShowDrag;
        }

        private void OnDestroy()
        {
            person.Clicked -= OnPersonClicked;
            personZone.Dropped -= OnPersonDropped;
            rowZone.Dropped -= OnRowDropped;
            rerollZone.Dropped -= OnRerollDropped;
        }

        public void Show(SettlerRow row)
        {
            // Nie w Awake: lista bywa odświeżana, zanim pierwszy raz się pokaże.
            slots ??= new ViewPool<DieSlotView>(slotPrefab, diceContainer, OnSlotCreated);
            this.row = row;
            residentId = row.ResidentId;
            nameText.text = row.Name;
            nameText.color = row.IsAway ? UiColors.Muted : UiColors.Text;
            person.Bind(row.ResidentId, row.Portrait, row.CanJoinCrew, row.IsAway);
            stressBar.Show(row.Stress, row.StressMarks);
            statusesText.text = row.Statuses;
            detailsText.text = row.Details;
            personTooltip.Text = row.PersonTooltip;
            diceTooltip.Text = row.DiceTooltip;

            slots.Show(row.Dice, (slot, die) => slot.Show(residentId, die));
            awayBlock.SetActive(row.IsAway || row.BlockedReason != null);
            awayIcon.SetActive(row.IsAway);
            awayText.text = row.AwayZone ?? row.BlockedReason;
            awayText.color = row.IsAway ? UiColors.Muted : UiColors.Warning;
            ShowReroll(row.Rerolls);
            ShowRation(row.Ration);
            chips.SetActive(row.Rerolls > 0 || row.Ration != null);
        }

        public void SetSelected(bool value)
        {
            selected = value;
            ShowDrag();
        }

        private void ShowReroll(int left)
        {
            rerollZone.gameObject.SetActive(left > 0);
            rerollText.text = left.ToString();
            ShowDrag();
        }

        private void ShowRation(SettlerRation ration)
        {
            rationButton.gameObject.SetActive(ration != null);
            if (ration == null)
                return;
            rationBackground.color = ration.Reserved ? UiColors.ToggleOn : UiColors.ToggleOff;
            rationButton.interactable = ration.CanToggle;
            rationTooltip.Text = ration.Tooltip;
        }

        private void OnSlotCreated(DieSlotView slot)
        {
            slot.TakeBackRequested += dieIndex => TakeBackRequested?.Invoke(residentId, dieIndex);
        }

        // Trzymana kość tej osoby: gdzie na wierszu można ją upuścić (przerzut wolnej, odłożenie położonej).
        private void ShowDrag()
        {
            DieView held = DieDrag.Current;
            SettlerDie own = held != null && row != null && held.ResidentId == residentId ? row.Dice.Find(die => die.Index == held.DieIndex) : null;
            rerollBackground.color = own != null && own.CanReroll ? UiColors.DropTarget : UiColors.ControlBorder;
            bool marked = own != null || selected;
            UiSkin.PaintOutlined(rowBackground, rowFill, marked ? UiColors.Primary : UiColors.PanelBorder, marked ? UiColors.SelectedFill : UiColors.Panel, UiSkin.PanelScale);
        }

        private void OnPersonClicked(PersonTokenView token)
        {
            PersonClicked?.Invoke(token.ResidentId);
        }

        private void OnPersonDropped(PersonTokenView token)
        {
            PersonReturned?.Invoke(token.ResidentId);
        }

        private void OnRowDropped(DieView die)
        {
            TakeBackRequested?.Invoke(die.ResidentId, die.DieIndex);
        }

        private void OnRerollDropped(DieView die)
        {
            if (die.ResidentId == residentId)
                RerollRequested?.Invoke(residentId, die.DieIndex);
        }
    }
}
