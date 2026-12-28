namespace UI
{
    public enum CardTone { Normal, Warning, Good }

    /// <summary>
    /// Rola: treść wydarzenia albo czynności w osadzie: co się dzieje, co można zrobić, ile to kosztuje i co daje.
    /// Z TargetId przyjmuje kości (cel przydziału), bez niego jest tylko informacją.
    /// Tylko dane. Tworzy: UiDayCards. Używane przez: PlaceBadges.
    /// </summary>
    public class DayCard
    {
        public const string AnyDie = "+";

        public string IconId;
        public bool IsEvent;
        public string Title;
        public CardTone Tone;
        public string Detail = "";
        // Skutek; kolory (premia, ostrzeżenie) są już w tekście.
        public string Effect = "";
        // Najkrótsza wersja obok ikony, np. "jutro", "1/3".
        public string Short = "";
        public string TargetId;
        // Podpis pustego miejsca: "+" albo wymagana wartość, np. "4+".
        public string SlotLabel = AnyDie;
        // Czy zmieści się jeszcze jedna kość; Blocked: miejsce jest, ale brakuje materiału.
        public bool HasRoom;
        public bool Blocked;
        public string Tooltip = "";
    }
}
