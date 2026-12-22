using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jeden sektor na mapie labiryntu: kolor wg stanu wiedzy, krótki opis, ramka zaznaczenia,
    /// podpowiedź ze szczegółami; kliknięcie wybiera sektor jako cel planu.
    /// Wejście: pozycja (Setup), stan gry (Show). Zmienia: tylko własne UI.
    /// Używane przez: ExpeditionPanelView.
    /// </summary>
    public class SectorCellView : MonoBehaviour
    {
        // Ciemniej = mniej wiadomo. Baza w stonowanej zieleni (swoje, bezpieczne).
        // Nieznane i niedostępne prawie znikają: wzrok ma iść do tego, co wiadomo, i do granicy (?).
        private static readonly Color HiddenColor = new Color32(0x1B, 0x1F, 0x24, 0x40);
        private static readonly Color FrontierColor = new Color32(0x29, 0x30, 0x39, 0xFF);
        private static readonly Color MappedColor = new Color32(0x34, 0x41, 0x51, 0xFF);
        private static readonly Color ExploredColor = new Color32(0x40, 0x4E, 0x60, 0xFF);
        private static readonly Color BaseColor = new Color32(0x2F, 0x4A, 0x3B, 0xFF);
        // Lokacja fabularna (Komora, Wyjście): cel gry, wyróżniony ciepłym tłem, żeby był widoczny na mapie.
        private static readonly Color LocationColor = new Color32(0x4E, 0x46, 0x2E, 0xFF);

        // Sektor zgodny ze wskazówkami: ten sam ciepły odcień, ale przygaszony (cel możliwy, nie znaleziony).
        private static readonly Color PossibleColor = new Color32(0x39, 0x36, 0x2B, 0xFF);

        [SerializeField] private Image background;
        [SerializeField] private Outline selection;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button button;
        [SerializeField] private TooltipTrigger tooltip;

        public event Action<GridPosition> Clicked;

        private GridPosition position;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(position));
        }

        public void Setup(GridPosition gridPosition)
        {
            position = gridPosition;
        }

        public void Show(GameState state, Sector sector, bool selected, Expedition expedition)
        {
            bool frontier = !sector.IsKnown && LabyrinthRules.IsFrontier(state.Labyrinth, sector);
            bool possible = UiClueText.PossibleGoals(state, sector).Count > 0;
            background.color = sector.IsBase ? BaseColor
                : EscapeRules.IsLocationVisible(sector) ? LocationColor
                : possible ? PossibleColor
                : sector.State == SectorState.Explored ? ExploredColor
                : sector.State == SectorState.Mapped ? MappedColor
                : frontier ? FrontierColor : HiddenColor;
            selection.enabled = selected;
            label.text = UiExpeditionText.SectorCell(state, sector, expedition);
            tooltip.Text = sector.IsKnown || frontier || possible ? UiExpeditionText.SectorTooltip(state, sector) : "";
            button.interactable = sector.IsKnown || frontier;
        }
    }
}
