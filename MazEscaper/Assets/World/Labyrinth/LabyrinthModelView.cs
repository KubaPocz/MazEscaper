using System.Collections.Generic;
using System.Linq;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: makieta labiryntu wokół osady: strefy, mury, wybrany cel, droga ekipy i zapowiedziane zamknięcie.
    /// Kształty bierze z tych samych linii i reguł co mapa 2D. Bryły powstają od nowa tylko tam, gdzie coś się zmieniło.
    /// Zmienia: tylko własne obiekty i wspólny wybór celu. Używane przez: GameController (lista widoków).
    /// </summary>
    public class LabyrinthModelView : GameView
    {
        // Płaskiej siatki nie da się oświetlić, więc tuż po pojawieniu się labirynt ma choć trochę wysokości.
        private const float MinScale = 0.02f;

        [SerializeField] private LabyrinthPalette palette;
        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private Transform model;
        [SerializeField] private LabyrinthGround ground;

        private readonly List<ModelPart> zones = new List<ModelPart>();
        private readonly List<string> zoneKeys = new List<string>();
        private ModelPart walls;
        private ModelPart marks;
        private ModelPart hover;
        private string wallsKey;
        private GameState state;
        private Labyrinth shown;
        private int? hovered;

        private void Awake()
        {
            walls = new ModelPart("Walls", model, true);
            marks = new ModelPart("Marks", model, false);
            hover = new ModelPart("Hover", model, false);
            selection.Changed += Refresh;
            worldCamera.PlaceChanged += OnPlaceChanged;
            ground.Hovered += OnHovered;
            ground.Left += OnLeft;
            ground.Clicked += OnClicked;
            ground.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            selection.Changed -= Refresh;
            worldCamera.PlaceChanged -= OnPlaceChanged;
            ground.Hovered -= OnHovered;
            ground.Left -= OnLeft;
            ground.Clicked -= OnClicked;
            foreach (ModelPart part in zones.Concat(new[] { walls, marks, hover }))
                part.Destroy();
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void LateUpdate()
        {
            float height = LabyrinthReveal.At(worldCamera.Distance);
            model.gameObject.SetActive(height > 0);
            model.localScale = new Vector3(1, Mathf.Max(MinScale, height), 1);
        }

        private void Refresh()
        {
            if (shown != state.Labyrinth)
                CreateZones();
            foreach (Sector sector in shown.All)
            {
                if (!sector.IsBase)
                    RefreshZone(sector);
            }
            List<MapLine> lines = MapLines.Build(state, null, null);
            RefreshWalls(lines);
            RefreshMarks(lines);
        }

        // Nowa gra albo wczytany zapis: inny labirynt, więc strefy powstają od nowa.
        private void CreateZones()
        {
            foreach (ModelPart zone in zones)
                zone.Destroy();
            zones.Clear();
            zoneKeys.Clear();
            wallsKey = null;
            SetHovered(null);
            shown = state.Labyrinth;
            foreach (Sector sector in shown.All)
            {
                zones.Add(new ModelPart("Zone_" + sector.Label, model, true));
                zoneKeys.Add(null);
            }
        }

        private void RefreshZone(Sector sector)
        {
            ZoneLook look = ZoneLooks.Of(state, sector, selection.Goal);
            string key = sector.IsKnown ? $"{look}:{PassagesOf(sector)}" : look.ToString();
            if (zoneKeys[sector.Id] == key)
                return;
            zoneKeys[sector.Id] = key;
            var mesh = new SolidMesh();
            ZoneModel.Build(mesh, shown, sector, look, palette);
            zones[sector.Id].Show(mesh);
        }

        // Mury zależą tylko od tego, co zmapowane, i od przejść.
        private void RefreshWalls(List<MapLine> lines)
        {
            string key = string.Join(";", shown.All.Where(sector => sector.IsKnown).Select(sector => $"{sector.Id}:{PassagesOf(sector)}"));
            if (wallsKey == key)
                return;
            wallsKey = key;
            var mesh = new SolidMesh();
            LabyrinthWalls.Build(mesh, lines, palette);
            walls.Show(mesh);
        }

        private void RefreshMarks(List<MapLine> lines)
        {
            var mesh = new SolidMesh();
            foreach (MapLine line in lines)
            {
                if (line.Kind == MapLineKind.Closing)
                    LabyrinthMarks.AddClosing(mesh, line.Points, palette.Closing);
            }
            if (selection.Target is int target)
            {
                LabyrinthMarks.AddOutline(mesh, MapGeometry.Outline(shown.Get(target).Shape), palette.Selection);
                List<int> path = LabyrinthRules.KnownPath(shown, target);
                if (path != null)
                    LabyrinthMarks.AddRoute(mesh, LabyrinthRoute.Points(shown, path), palette.Route);
            }
            marks.Show(mesh);
        }

        private static string PassagesOf(Sector sector)
        {
            return string.Join(",", sector.Passages.OrderBy(id => id));
        }

        // ---------- mysz ----------

        private void OnPlaceChanged()
        {
            bool overLabyrinth = worldCamera.Place == WorldPlace.Labyrinth;
            ground.gameObject.SetActive(overLabyrinth);
            if (!overLabyrinth)
                OnLeft();
        }

        private void OnHovered(Vector2 mapPoint, Vector2 screenPoint)
        {
            Sector sector = SectorAt(mapPoint);
            if (sector?.Id == hovered)
                return;
            SetHovered(sector);
            if (TooltipView.Current == null)
                return;
            if (sector != null)
                TooltipView.Current.Show(UiExpeditionText.SectorTooltip(state, sector), screenPoint);
            else
                TooltipView.Current.Hide();
        }

        private void OnLeft()
        {
            if (!hovered.HasValue)
                return;
            SetHovered(null);
            if (TooltipView.Current != null)
                TooltipView.Current.Hide();
        }

        // Kliknięcie osady wraca do niej kamerą.
        private void OnClicked(Vector2 mapPoint)
        {
            Sector sector = SectorAt(mapPoint);
            if (sector == null)
                return;
            if (sector.IsBase)
                worldCamera.Show(WorldPlace.Settlement);
            else
                selection.Toggle(sector.Id);
        }

        private void SetHovered(Sector sector)
        {
            hovered = sector?.Id;
            var mesh = new SolidMesh();
            if (sector != null)
                LabyrinthMarks.AddOutline(mesh, MapGeometry.Outline(sector.Shape), palette.Hover);
            hover.Show(mesh);
        }

        private Sector SectorAt(Vector2 mapPoint)
        {
            return shown.All.FirstOrDefault(sector => MapGeometry.Contains(sector.Shape, mapPoint));
        }
    }
}
