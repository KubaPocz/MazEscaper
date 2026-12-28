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

        public Mood(DayTime time, float dread, IReadOnlyCollection<string> eventIds)
        {
            Time = time;
            Dread = dread;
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
