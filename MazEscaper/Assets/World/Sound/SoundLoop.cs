using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: dźwięk grający w kółko: co, kiedy i jak głośno. Muzyka i otoczenie mają osobne suwaki w ustawieniach.
    /// Ustawiane w SoundBank. Używane przez: SoundDirector.
    /// </summary>
    [Serializable]
    public class SoundLoop
    {
        public AudioClip Clip;
        public bool IsMusic;
        public MoodCondition When = new MoodCondition { Times = DayTime.Any };
        public SoundPlaces Where = SoundPlaces.Everywhere;
        [Range(0, 1)] public float Volume = 1;
        [Tooltip("Cichy, dopóki daleko do końca, i coraz głośniejszy w ostatnich dniach.")]
        public bool GrowsWithDread;

        /// <summary>Głośność przed suwakiem gracza; 0 = nie gra.</summary>
        public float VolumeIn(Mood mood, SoundPlaces place)
        {
            if ((Where & place) == 0 || !When.Fits(mood))
                return 0;
            return GrowsWithDread ? Volume * mood.Dread : Volume;
        }
    }
}
