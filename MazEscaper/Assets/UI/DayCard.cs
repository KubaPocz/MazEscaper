namespace UI
{
    public enum CardTone { Normal, Warning, Good }

    /// <summary>
    /// Rola: treść jednej karty panelu "Dzis w osadzie": co się dzieje albo co można zrobić, ile to kosztuje i co daje.
    /// Karta z TargetId przyjmuje kości (cel przydziału), bez niego jest tylko informacją.
    /// Tylko dane. Tworzy: UiDayCards. Używane przez: DayCardView.
    /// </summary>
    public class DayCard
    {
        public string IconId;
        public string Title;
        public CardTone Tone;
        public string Detail = "";
        // Skutek; kolory (premia, ostrzeżenie) są już w tekście.
        public string Effect = "";
        public string TargetId;
        // Podpis pustego miejsca: "+" albo wymagana wartość, np. "4+".
        public string SlotLabel = "+";
        // Czy zmieści się jeszcze jedna kość; Blocked: miejsce jest, ale brakuje materiału.
        public bool HasRoom;
        public bool Blocked;
        public string Tooltip = "";
    }
}
