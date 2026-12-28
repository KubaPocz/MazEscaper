namespace Core
{
    /// <summary>
    /// Rola: jedno ważne zdarzenie gry jako dane (bez tekstu): historia osadnika (ResidentId) i oś dni na ekranie końca.
    /// Teksty składa UI. Dopisuje: ChronicleSystem.
    /// </summary>
    public class ChronicleEntry
    {
        public int Day { get; }
        public ChronicleKind Kind { get; }
        // Kogo dotyczy; null = cała osada.
        public int? ResidentId { get; }
        // Id albo numer zależny od Kind; puste, gdy niepotrzebne.
        public string Detail { get; }

        public ChronicleEntry(int day, ChronicleKind kind, int? residentId = null, string detail = "")
        {
            Day = day;
            Kind = kind;
            ResidentId = residentId;
            Detail = detail ?? "";
        }
    }
}
