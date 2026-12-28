using System;
using System.Collections.Generic;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okrągła mapa labiryntu (GDD 6.1, 10.1): strefy wokół kwadratowej osady, ściany z przejściami, droga do wybranej
    /// strefy i napisy. Kliknięcie strefy zgłasza SectorClicked.
    /// Zmienia: tylko własne UI. Używane przez: ExpeditionPanelView.
    /// </summary>
    public class LabyrinthMapView : MonoBehaviour
    {
        private const float LabelWidth = 132f;
        private const float LabelHeight = 84f;

        [SerializeField] private RectTransform sectorLayer;
        [SerializeField] private MapLinesGraphic linesGraphic;
        [SerializeField] private RectTransform labelLayer;
        [SerializeField] private TMP_Text labelPrefab;

        public event Action<int> SectorClicked;

        private readonly List<SectorGraphic> graphics = new List<SectorGraphic>();
        private readonly List<TooltipTrigger> tooltips = new List<TooltipTrigger>();
        private readonly List<TMP_Text> labels = new List<TMP_Text>();
        private Labyrinth shown;

        // selected: wybrany cel (null = nic); expedition: ekipa w drodze albo zaplanowana (null = brak).
        // focus: cel, którego strefy mapa podświetla; null = oba (podpisy "Komora?" i "Wyjscie?" widać zawsze).
        public void Show(GameState state, int? selected, Expedition expedition, SectorLocation? focus = null)
        {
            if (shown != state.Labyrinth)
                Build(state.Labyrinth);
            foreach (Sector sector in state.Labyrinth.All)
            {
                graphics[sector.Id].color = Fill(state, sector, focus);
                tooltips[sector.Id].Text = UiExpeditionText.SectorTooltip(state, sector);
                labels[sector.Id].text = UiMapText.Label(state, sector, expedition);
            }
            int? target = expedition != null ? expedition.Target : selected;
            List<int> route = target.HasValue ? LabyrinthRules.KnownPath(state.Labyrinth, target.Value) : null;
            linesGraphic.SetLines(MapLines.Build(state, target, route));
        }

        private static Color Fill(GameState state, Sector sector, SectorLocation? focus)
        {
            if (sector.IsBase)
                return UiColors.MapSettlement;
            if (EscapeRules.IsLocationVisible(sector))
                return UiColors.MapClue;
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (focus.HasValue ? possible.Contains(focus.Value) : possible.Count > 0)
                return UiColors.MapClue;
            return sector.IsKnown ? UiColors.MapKnown : UiColors.MapUnknown;
        }

        // Nowa gra albo wczytany zapis: inny labirynt, więc strefy powstają od nowa.
        private void Build(Labyrinth labyrinth)
        {
            foreach (SectorGraphic graphic in graphics)
                Destroy(graphic.gameObject);
            foreach (TMP_Text label in labels)
                Destroy(label.gameObject);
            graphics.Clear();
            tooltips.Clear();
            labels.Clear();
            shown = labyrinth;

            float radius = Mathf.Min(sectorLayer.rect.width, sectorLayer.rect.height) / 2f;
            foreach (Sector sector in labyrinth.All)
            {
                SectorGraphic graphic = CreateGraphic(sector);
                graphics.Add(graphic);
                tooltips.Add(graphic.gameObject.AddComponent<TooltipTrigger>());

                TMP_Text label = Instantiate(labelPrefab, labelLayer);
                label.name = "Label_" + sector.Label;
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(LabelWidth, LabelHeight);
                label.rectTransform.anchoredPosition = MapGeometry.LabelPoint(sector.Shape) * radius;
                labels.Add(label);
            }
            // Osada leży na pierwszym kręgu, więc musi być na wierzchu.
            graphics[Sector.BaseId].transform.SetAsLastSibling();
        }

        private SectorGraphic CreateGraphic(Sector sector)
        {
            var go = new GameObject("Sector_" + sector.Label, typeof(RectTransform), typeof(SectorGraphic), typeof(Button));
            go.layer = gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(sectorLayer, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var graphic = go.GetComponent<SectorGraphic>();
            graphic.SetShape(sector.Shape);
            var button = go.GetComponent<Button>();
            button.targetGraphic = graphic;
            // Mapę obsługuje mysz; strzałki nie przeskakują po strefach.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            int id = sector.Id;
            button.onClick.AddListener(() => SectorClicked?.Invoke(id));
            return graphic;
        }
    }
}
