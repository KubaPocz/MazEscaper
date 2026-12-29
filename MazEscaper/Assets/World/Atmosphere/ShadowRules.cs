using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: jak głęboko w osadę sięga cień labiryntu o danej porze i przy danej liczbie dni do końca.
    /// Zmienia: nic (czyste funkcje). Używane przez: LivingShadow.
    /// </summary>
    public static class ShadowRules
    {
        // Brzeg cienia w metrach od ogniska, licząc w stronę, z której cień idzie. Ujemny: minął już ognisko.
        public const float Nowhere = 100;
        public const float Everywhere = -100;

        private const float MorningStart = 40;
        private const float MorningEnd = 8;
        private const float DayStart = 60;
        private const float DayEnd = 18;
        private const float EveningStart = 14;
        private const float EveningEnd = -60;

        public static float EdgeOf(Mood mood)
        {
            switch (mood.Time)
            {
                case DayTime.Escaped: return Nowhere;
                case DayTime.Trapped: return Everywhere;
                case DayTime.Morning: return Mathf.Lerp(MorningStart, MorningEnd, mood.Shadow);
                case DayTime.Evening: return Mathf.Lerp(EveningStart, EveningEnd, mood.Shadow);
                default: return Mathf.Lerp(DayStart, DayEnd, mood.Shadow);
            }
        }
    }
}
