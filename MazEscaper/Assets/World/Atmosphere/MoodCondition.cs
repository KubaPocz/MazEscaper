using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: kiedy widać efekt nastroju: pora, a przy podanym wydarzeniu lub grozie także one (wszystko naraz).
    /// Ustawiane w Inspectorze. Używane przez: MoodEffect.
    /// </summary>
    [Serializable]
    public struct MoodCondition
    {
        public DayTime Times;
        [Tooltip("Id wydarzenia w osadzie; puste: bez warunku.")]
        public string EventId;
        [Range(0, 1)] public float MinDread;

        public bool Fits(Mood mood)
        {
            return (Times & mood.Time) != 0 && mood.Dread >= MinDread && (string.IsNullOrEmpty(EventId) || mood.Has(EventId));
        }
    }
}
