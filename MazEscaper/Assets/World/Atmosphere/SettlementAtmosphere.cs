using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace World
{
    /// <summary>
    /// Rola: nastrój świata 3D: światło, kolory obrazu, ziemia i efekty pasujące do pory dnia, wydarzeń i dni do końca.
    /// Co ma być widać, mówi MoodRules, a jak to wygląda, MoodPalette. Przejścia są płynne.
    /// Zmienia: słońce, światło otoczenia, własny Volume i efekty pod sobą. Używane przez: GameController (lista widoków).
    /// </summary>
    public class SettlementAtmosphere : GameView
    {
        private const float VolumePriority = 50;
        // Świecą tylko naprawdę jasne rzeczy: ogień i lampy, nie jasne ściany.
        private const float BloomThreshold = 0.95f;
        private const float BloomScatter = 0.65f;
        private const float VignetteSmoothness = 0.5f;

        [SerializeField] private MoodPalette palette;
        [SerializeField] private Light sun;
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private MoodGround ground;
        [SerializeField] private MainMenuView menu;
        [SerializeField] private float sharpness = 2.2f;

        private MoodEffect[] effects;
        private GameState shown;
        private Mood mood;
        private LightLook look;
        private ColorAdjustments colors;
        private WhiteBalance balance;
        private Vignette vignette;
        private Bloom bloom;
        private VolumeProfile profile;

        /// <summary>Nastrój, który teraz widać; ten sam słychać.</summary>
        public Mood Mood => mood;

        private void Awake()
        {
            effects = GetComponentsInChildren<MoodEffect>(true);
            sun.useColorTemperature = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Własny profil w pamięci: zmiany w pliku projektu zostałyby po wyjściu z gry.
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            colors = profile.Add<ColorAdjustments>();
            balance = profile.Add<WhiteBalance>();
            vignette = profile.Add<Vignette>();
            bloom = profile.Add<Bloom>();
            bloom.threshold.Override(BloomThreshold);
            bloom.scatter.Override(BloomScatter);
            vignette.smoothness.Override(VignetteSmoothness);
            var volume = gameObject.AddComponent<Volume>();
            volume.priority = VolumePriority;
            volume.sharedProfile = profile;
        }

        private void OnDestroy()
        {
            Destroy(profile);
        }

        public override void Render(GameState state)
        {
            bool atOnce = shown != state;
            shown = state;
            mood = menu.IsOpen ? MoodRules.InMenu() : MoodRules.Of(state);
            ground.Apply(mood);
            foreach (MoodEffect effect in effects)
                effect.Apply(mood, atOnce);
            if (atOnce)
                Use(palette.Of(mood, worldCamera.Distance));
        }

        private void LateUpdate()
        {
            if (shown == null)
                return;
            Use(LightLook.Lerp(look, palette.Of(mood, worldCamera.Distance), 1 - Mathf.Exp(-sharpness * Time.unscaledDeltaTime)));
        }

        private void Use(LightLook newLook)
        {
            look = newLook;
            // Obrócone ujęcie ma to samo światło co zwykłe.
            sun.transform.rotation = Quaternion.Euler(look.SunPitch, look.SunYaw + worldCamera.ShotTurn, 0);
            sun.color = look.SunColor;
            sun.intensity = look.SunPower;
            sun.shadowStrength = look.ShadowStrength;
            RenderSettings.ambientSkyColor = look.Sky;
            RenderSettings.ambientEquatorColor = look.Sides;
            RenderSettings.ambientGroundColor = look.Ground;
            colors.postExposure.Override(look.Exposure);
            colors.contrast.Override(look.Contrast);
            colors.saturation.Override(look.Saturation);
            colors.colorFilter.Override(look.Filter);
            balance.temperature.Override(look.Temperature);
            vignette.intensity.Override(look.Vignette);
            bloom.intensity.Override(look.Bloom);
        }
    }
}
