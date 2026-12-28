using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: komplet ustawień światła i obrazu dla jednego nastroju. Dwa komplety da się płynnie zmieszać.
    /// Tylko dane. Używane przez: MoodPalette, SettlementAtmosphere.
    /// </summary>
    [Serializable]
    public struct LightLook
    {
        [Header("Słońce albo księżyc")]
        public float SunPitch;
        public float SunYaw;
        public float SunPower;
        public Color SunColor;
        [Range(0, 1)] public float ShadowStrength;
        [Header("Światło otoczenia")]
        public Color Sky;
        public Color Sides;
        public Color Ground;
        [Header("Obraz")]
        public float Exposure;
        public float Contrast;
        public float Saturation;
        public Color Filter;
        public float Temperature;
        [Range(0, 1)] public float Vignette;
        public float Bloom;

        public static LightLook Lerp(LightLook a, LightLook b, float part)
        {
            return new LightLook
            {
                SunPitch = Mathf.Lerp(a.SunPitch, b.SunPitch, part),
                SunYaw = Mathf.LerpAngle(a.SunYaw, b.SunYaw, part),
                SunPower = Mathf.Lerp(a.SunPower, b.SunPower, part),
                SunColor = Color.Lerp(a.SunColor, b.SunColor, part),
                ShadowStrength = Mathf.Lerp(a.ShadowStrength, b.ShadowStrength, part),
                Sky = Color.Lerp(a.Sky, b.Sky, part),
                Sides = Color.Lerp(a.Sides, b.Sides, part),
                Ground = Color.Lerp(a.Ground, b.Ground, part),
                Exposure = Mathf.Lerp(a.Exposure, b.Exposure, part),
                Contrast = Mathf.Lerp(a.Contrast, b.Contrast, part),
                Saturation = Mathf.Lerp(a.Saturation, b.Saturation, part),
                Filter = Color.Lerp(a.Filter, b.Filter, part),
                Temperature = Mathf.Lerp(a.Temperature, b.Temperature, part),
                Vignette = Mathf.Lerp(a.Vignette, b.Vignette, part),
                Bloom = Mathf.Lerp(a.Bloom, b.Bloom, part)
            };
        }
    }
}
