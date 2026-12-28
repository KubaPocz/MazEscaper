using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: wygląd nakładany na porę dnia (wydarzenie albo groza) i to, jak mocno działa w dzień, a jak wieczorem.
    /// Ustawiane w Inspectorze. Używane przez: MoodPalette.
    /// </summary>
    [Serializable]
    public struct MoodLayer
    {
        public LightLook Look;
        [Range(0, 1)] public float ByDay;
        [Range(0, 1)] public float ByEvening;

        public LightLook Over(LightLook below, DayTime time, float amount)
        {
            return LightLook.Lerp(below, Look, amount * (time == DayTime.Evening ? ByEvening : ByDay));
        }
    }

    /// <summary>Rola: wygląd wydarzenia o podanym id.</summary>
    [Serializable]
    public struct EventLayer
    {
        public string EventId;
        public MoodLayer Layer;
    }
}
