using System.Collections.Generic;

namespace World
{
    /// <summary>
    /// Rola: nastrój osady wyliczony ze stanu gry: pora, trwające wydarzenia i groza zbliżającego się końca (0..1).
    /// Tylko dane. Tworzy: MoodRules. Używane przez: SettlementAtmosphere, efekty nastroju.
    /// </summary>
    public readonly struct Mood
    {
        private readonly IReadOnlyCollection<string> eventIds;

        public DayTime Time { get; }
        public float Dread { get; }
        /// <summary>Jak blisko podszedł cień labiryntu: 0 pierwszego dnia, 1 ostatniego.</summary>
        public float Shadow { get; }

        public Mood(DayTime time, float dread, IReadOnlyCollection<string> eventIds, float shadow = 0)
        {
            Time = time;
            Dread = dread;
            Shadow = shadow;
            this.eventIds = eventIds;
        }

        public bool Has(string eventId)
        {
            foreach (string id in eventIds)
            {
                if (id == eventId)
                    return true;
            }
            return false;
        }
    }
}
