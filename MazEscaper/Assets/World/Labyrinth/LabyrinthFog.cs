using System.Collections.Generic;
using System.Linq;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: ruchoma mgła nad nieznanymi strefami; po zmapowaniu strefy cofa się. O wyglądzie strefy decyduje ZoneLooks,
    /// więc kolor wskazówek jest ten sam co na mapie 2D. Z bliska, nad osadą i przy ekipie, mgły nie ma.
    /// Zmienia: tylko własną warstwę obrazu. Używane przez: GameController (lista widoków).
    /// </summary>
    [RequireComponent(typeof(ScreenVeil))]
    public class LabyrinthFog : GameView
    {
        private static readonly int ZonesId = Shader.PropertyToID("_Zones");
        private static readonly int OldZonesId = Shader.PropertyToID("_OldZones");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int HalfSizeId = Shader.PropertyToID("_HalfSize");
        private static readonly int TopId = Shader.PropertyToID("_Top");
        // Tuż pod oznaczeniami celu, drogi i zamykanych przejść.
        private const float Top = LabyrinthWalls.Height + 1.9f;

        [SerializeField] private LabyrinthSelection selection;
        [SerializeField] private SettlementCamera worldCamera;
        [Tooltip("Ile sekund mgła schodzi ze zmapowanej strefy.")]
        [SerializeField] private float clearSeconds = 2.5f;

        private ScreenVeil veil;
        private Texture2D zones;
        private Texture2D oldZones;
        private FogMap map;
        private Labyrinth shown;
        private GameState state;
        private string key;
        private float blend = 1;

        private void Awake()
        {
            veil = GetComponent<ScreenVeil>();
            zones = CreateTexture();
            oldZones = CreateTexture();
            selection.Changed += Refresh;
        }

        private void OnDestroy()
        {
            selection.Changed -= Refresh;
            Destroy(zones);
            Destroy(oldZones);
        }

        private static Texture2D CreateTexture()
        {
            return new Texture2D(FogMap.Size, FogMap.Size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp };
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            Refresh();
        }

        private void LateUpdate()
        {
            if (shown == null)
                return;
            float strength = LabyrinthReveal.At(worldCamera.Distance);
            veil.Show(strength);
            // Mgła schodzi dopiero wtedy, gdy gracz na nią patrzy.
            if (strength <= 0)
                return;
            blend = Mathf.MoveTowards(blend, 1, Time.unscaledDeltaTime / clearSeconds);
            veil.Material.SetFloat(BlendId, blend);
            veil.Material.SetFloat(TopId, Top * strength);
        }

        private void Refresh()
        {
            if (state == null)
                return;
            bool atOnce = shown != state.Labyrinth;
            if (atOnce)
            {
                shown = state.Labyrinth;
                map = new FogMap(shown);
                key = null;
            }
            var covered = new HashSet<int>(shown.All.Where(sector => LabyrinthModelView.IsRoofed(state, sector)).Select(sector => sector.Id));
            var fitting = new HashSet<int>(shown.All.Where(sector => ZoneLooks.Of(state, sector, selection.Goal) == ZoneLook.Fitting).Select(sector => sector.Id));
            string newKey = string.Join(",", covered) + ";" + string.Join(",", fitting);
            if (newKey == key)
                return;
            key = newKey;
            (zones, oldZones) = (oldZones, zones);
            zones.SetPixels32(map.Paint(covered.Contains, fitting.Contains));
            zones.Apply();
            blend = atOnce ? 1 : 0;
            veil.Material.SetTexture(ZonesId, zones);
            veil.Material.SetTexture(OldZonesId, oldZones);
            veil.Material.SetFloat(HalfSizeId, FogMap.HalfSize);
        }
    }
}
