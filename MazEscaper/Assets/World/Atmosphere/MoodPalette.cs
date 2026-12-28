using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: wygląd wszystkich nastrojów osady w jednym miejscu i ich składanie: pora, potem wydarzenia, na końcu groza.
    /// Zmienia: nic. Używane przez: SettlementAtmosphere.
    /// </summary>
    [CreateAssetMenu(menuName = "MazEscaper/Mood Palette")]
    public class MoodPalette : ScriptableObject
    {
        [SerializeField] private LightLook morning;
        [SerializeField] private LightLook day;
        [SerializeField] private LightLook evening;
        [Tooltip("Wieczór nad całym labiryntem: jaśniejszy, bo wtedy planuje się wyprawę.")]
        [SerializeField] private LightLook eveningMap;
        [Tooltip("Noc po przegranej.")]
        [SerializeField] private LightLook trapped;
        [SerializeField] private List<EventLayer> events = new List<EventLayer>();
        [Tooltip("Ostatni dzień przed zamknięciem labiryntu, z bliska i nad całym labiryntem.")]
        [SerializeField] private MoodLayer dread;
        [SerializeField] private LightLook dreadMap;

        // distance: 0 nad osadą, 1 nad całym labiryntem.
        public LightLook Of(Mood mood, float distance)
        {
            LightLook look = Of(mood.Time, distance);
            foreach (EventLayer layer in events)
            {
                if (mood.Has(layer.EventId))
                    look = layer.Layer.Over(look, mood.Time, 1);
            }
            MoodLayer end = dread;
            end.Look = LightLook.Lerp(dread.Look, dreadMap, distance);
            return end.Over(look, mood.Time, mood.Dread);
        }

        private LightLook Of(DayTime time, float distance)
        {
            switch (time)
            {
                // Nad labiryntem poranek ma światło dnia: pomarańczowy mają tam strefy zgodne ze wskazówkami.
                case DayTime.Morning:
                case DayTime.Escaped: return LightLook.Lerp(morning, day, distance);
                case DayTime.Evening: return LightLook.Lerp(evening, eveningMap, distance);
                case DayTime.Trapped: return trapped;
                default: return day;
            }
        }
    }
}
