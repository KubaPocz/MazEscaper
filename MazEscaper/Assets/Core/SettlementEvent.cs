namespace Core
{
    /// <summary>
    /// Rola: jedno wydarzenie w osadzie w czasie: od StartDay przez DurationDays dni.
    /// Zapowiedziane ma StartDay w przyszłości (jutro), a czas trwania wylosowany od razu, żeby prognoza była dokładna.
    /// Tylko dane. Tworzy: SettlementEventSystem. Trzyma: GameState.SettlementEvents.
    /// </summary>
    public class SettlementEvent
    {
        public SettlementEventDefinition Definition { get; }
        public int StartDay { get; }
        public int DurationDays { get; }

        public SettlementEvent(SettlementEventDefinition definition, int startDay, int durationDays)
        {
            Definition = definition;
            StartDay = startDay;
            DurationDays = durationDays;
        }

        public int LastDay => StartDay + DurationDays - 1;

        public bool IsActiveOn(int day)
        {
            return day >= StartDay && day <= LastDay;
        }

        // Ile dni zostało, licząc dany dzień (0 = już po wydarzeniu).
        public int DaysLeftOn(int day)
        {
            return day > LastDay ? 0 : LastDay - System.Math.Max(day, StartDay) + 1;
        }
    }
}
