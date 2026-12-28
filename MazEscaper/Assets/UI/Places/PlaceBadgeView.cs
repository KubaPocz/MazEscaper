using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: tabliczka miejsca w osadzie albo wydarzenia: ikona, wynik, pasek do progu i osoby z kośćmi.
    /// Gdy gracz trzyma kość, niebieska ramka znaczy "tu można", a pod kursorem widać nowy wynik albo powód odmowy.
    /// Wejście: Show. Zmienia: tylko własne UI; upuszczenie, zabranie kości i kliknięcie zgłasza zdarzeniami.
    /// Używane przez: PlacesView (budynki i wydarzenia).
    /// </summary>
    [RequireComponent(typeof(DieDropZone))]
    public class PlaceBadgeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float DimmedAlpha = 0.45f;

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private DieDropZone dropZone;
        [SerializeField] private Button plateButton;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private GameObject depletedIcon;
        [SerializeField] private GameObject slot;
        [SerializeField] private TMP_Text slotLabel;
        [SerializeField] private GameObject bar;
        [SerializeField] private RectTransform barFill;
        [SerializeField] private Image barFillImage;
        [SerializeField] private TMP_Text noteText;
        [SerializeField] private Button decisionButton;
        [SerializeField] private TMP_Text decisionLabel;
        [SerializeField] private TooltipTrigger tooltip;
        [SerializeField] private RectTransform crewContainer;
        [SerializeField] private PlaceCrewView crewPrefab;

        private ViewPool<PlaceCrewView> crew;
        private GameState state;
        private PlaceBadge badge;
        private bool hovered;
        // Drugie źródło najechania: sam budynek w świecie 3D.
        private bool buildingHovered;
        private bool selected;

        public event Action<int, int, string> DieDropped;
        public event Action<int, int> TakeBackRequested;
        public event Action<PlaceBadgeView> Clicked;

        public PlaceBadge Badge => badge;
        public bool Hovered => hovered || buildingHovered;
        /// <summary>Czy trzymana kość może tu trafić.</summary>
        public bool AcceptsDraggedDie { get; private set; }

        private void Awake()
        {
            dropZone.Dropped += DropDie;
            plateButton.onClick.AddListener(Click);
            decisionButton.onClick.AddListener(Click);
        }

        private void OnEnable()
        {
            DieDrag.Changed += Refresh;
            DetailsMode.Changed += OnDetailsChanged;
            Refresh();
        }

        private void OnDisable()
        {
            DieDrag.Changed -= Refresh;
            DetailsMode.Changed -= OnDetailsChanged;
            hovered = buildingHovered = false;
        }

        private void OnDestroy()
        {
            dropZone.Dropped -= DropDie;
        }

        public void Show(GameState state, PlaceBadge badge)
        {
            this.state = state;
            this.badge = badge;
            crew ??= new ViewPool<PlaceCrewView>(crewPrefab, crewContainer,
                view => view.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die));
            crew.Show(badge.Crew, (view, person) => view.Show(person));
            Refresh();
        }

        public void SetBuildingHovered(bool value)
        {
            buildingHovered = value;
            Refresh();
        }

        // Kość upuszczona na tabliczkę albo na budynek.
        public void DropDie(DieView die)
        {
            if (badge.TargetId != null)
                DieDropped?.Invoke(die.ResidentId, die.DieIndex, badge.TargetId);
        }

        public void Select(string placeId)
        {
            selected = badge != null && badge.PlaceId == placeId;
            Refresh();
        }

        public void Click()
        {
            if (badge.Action != PlaceAction.None)
                Clicked?.Invoke(this);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Refresh();
        }

        private void OnDetailsChanged(bool shown)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (badge == null)
                return;
            DieView held = DieDrag.Current;
            DropPreview preview = held != null && badge.TargetId != null
                ? DropPreview.Of(state, held.ResidentId, held.DieIndex, badge.TargetId) : null;
            bool details = DetailsMode.Shown && held == null;
            AcceptsDraggedDie = preview != null && preview.Allowed;

            ShowRest(details);
            if (held != null)
                ShowDrag(preview);
        }

        // Wygląd bez trzymanej kości.
        private void ShowRest(bool details)
        {
            icon.sprite = UiItemIcons.Get(badge.IconId);
            icon.color = ToneColor(badge);
            SetText(titleText, details ? badge.Title : "");
            SetText(valueText, details && badge.DetailsReplaceValue ? "" : badge.Value);
            SetText(noteText, details ? badge.Details : "");
            depletedIcon.SetActive(badge.Depleted);
            slot.SetActive(badge.ShowsSlot);
            slotLabel.text = badge.Requirement.Length > 0 ? badge.Requirement : DayCard.AnyDie;
            bar.SetActive(badge.Progress.HasValue);
            barFill.anchorMax = new Vector2(badge.Progress ?? 0f, 1f);
            // Pomarańczowy tylko dla premii z progu; czas wyprawy jest neutralny.
            barFillImage.color = badge.TargetId != null ? UiColors.Bonus : UiColors.TextSoft;
            decisionButton.gameObject.SetActive(badge.ButtonLabel.Length > 0);
            decisionLabel.text = badge.ButtonLabel;
            plateButton.interactable = badge.Action != PlaceAction.None;
            tooltip.Text = badge.Tooltip;
            canvasGroup.alpha = 1f;
            Paint(selected || badge.ButtonLabel.Length > 0 || Hovered && badge.Action != PlaceAction.None ? UiColors.Primary : UiColors.PanelBorder,
                selected ? UiColors.SelectedFill : UiColors.Panel);
        }

        private void ShowDrag(DropPreview preview)
        {
            tooltip.Text = "";
            if (preview == null)
            {
                // Miejsce bez kości gaśnie; to, z którego gracz wziął kość, zostaje bez zmian.
                canvasGroup.alpha = badge.TargetId == null ? DimmedAlpha : 1f;
                return;
            }
            if (Hovered)
            {
                SetText(valueText, preview.Value);
                SetText(noteText, preview.Note);
                bar.SetActive(false);
                slot.SetActive(false);
            }
            else if (preview.Allowed && badge.Value.Length == 0)
            {
                SetText(valueText, badge.ShowsSlot ? "" : badge.Requirement);
            }
            canvasGroup.alpha = preview.Allowed || Hovered ? 1f : DimmedAlpha;
            if (preview.Allowed)
                Paint(UiColors.Primary, Hovered ? UiColors.SelectedFill : UiColors.Panel);
        }

        private static Color ToneColor(PlaceBadge badge)
        {
            switch (badge.Tone)
            {
                case CardTone.Warning: return UiColors.Warning;
                case CardTone.Good: return UiColors.Good;
                default: return badge.Crew.Count > 0 || badge.Value.Length > 0 ? UiColors.Text : UiColors.Muted;
            }
        }

        private static void SetText(TMP_Text label, string text)
        {
            label.text = text;
            label.gameObject.SetActive(text.Length > 0);
        }

        private void Paint(Color borderColor, Color fillColor)
        {
            UiSkin.PaintOutlined(border, fill, borderColor, fillColor, UiSkin.RowScale);
        }
    }
}
