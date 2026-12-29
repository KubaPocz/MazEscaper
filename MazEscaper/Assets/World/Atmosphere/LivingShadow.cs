using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: żywy cień labiryntu: z każdym dniem podchodzi bliżej ogniska, wieczorem zalewa osadę, a światło go zatrzymuje.
    /// Jak daleko sięga, mówi ShadowRules. Nad labiryntem i przy ekipie znika. Na liście widoków stoi za SettlementAtmosphere.
    /// Zmienia: tylko własną warstwę obrazu. Używane przez: GameController (lista widoków).
    /// </summary>
    [RequireComponent(typeof(ScreenVeil))]
    public class LivingShadow : GameView
    {
        private static readonly int FrontId = Shader.PropertyToID("_Front");
        private static readonly int LightsId = Shader.PropertyToID("_Lights");
        private static readonly int LightCountId = Shader.PropertyToID("_LightCount");
        // Tyle samo co MAX_LIGHTS w shaderze.
        private const int MaxLights = 16;
        // Kierunek, z którego idzie cień: od muru widocznego u góry ekranu.
        private static readonly Vector3 From = new Vector3(0.8f, 0, -0.6f);

        [SerializeField] private SettlementAtmosphere atmosphere;
        [SerializeField] private SettlementCamera worldCamera;
        [Tooltip("Wokół ogniska zostaje tyle metrów bez cienia, także gdy ogień nie płonie.")]
        [SerializeField] private float campRadius = 8;
        [SerializeField] private float sharpness = 0.7f;

        private readonly Vector4[] lights = new Vector4[MaxLights];
        private ScreenVeil veil;
        private MoodLamp[] lamps;
        private GameState shown;
        private float edge;

        private void Awake()
        {
            veil = GetComponent<ScreenVeil>();
            lamps = atmosphere.GetComponentsInChildren<MoodLamp>(true);
        }

        public override void Render(GameState state)
        {
            if (shown != state)
                edge = ShadowRules.EdgeOf(atmosphere.Mood);
            shown = state;
        }

        private void LateUpdate()
        {
            if (shown == null)
                return;
            float target = ShadowRules.EdgeOf(atmosphere.Mood);
            edge = Mathf.Lerp(edge, target, 1 - Mathf.Exp(-sharpness * Time.unscaledDeltaTime));
            float strength = atmosphere.Mood.Time == DayTime.Escaped ? 0 : 1 - worldCamera.LabyrinthShown;
            veil.Show(strength);
            if (strength <= 0)
                return;
            // Obrócone ujęcie ma ten sam cień co zwykłe, tak jak światło.
            Vector3 from = Quaternion.Euler(0, worldCamera.ShotTurn, 0) * From;
            veil.Material.SetVector(FrontId, new Vector4(from.x, from.z, edge, 0));
            veil.Material.SetInteger(LightCountId, CollectLights());
            veil.Material.SetVectorArray(LightsId, lights);
        }

        private int CollectLights()
        {
            int count = 0;
            lights[count++] = new Vector4(0, 0, campRadius, 0);
            foreach (MoodLamp lamp in lamps)
            {
                if (lamp.SafeRadius <= 0 || count == MaxLights)
                    continue;
                Vector3 place = lamp.transform.position;
                lights[count++] = new Vector4(place.x, place.z, lamp.SafeRadius, 0);
            }
            return count;
        }
    }
}
