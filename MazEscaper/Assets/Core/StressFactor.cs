namespace Core
{
    /// <summary>
    /// Rola: jedna przyczyna zmiany stresu i o ile go zmienia (+ rośnie, - spada). Tylko dane.
    /// Tworzy: StressRules. Używają: StressSystem, podpowiedzi na ekranie.
    /// </summary>
    public class StressFactor
    {
        public StressReason Reason { get; }
        public int Delta { get; }

        public StressFactor(StressReason reason, int delta)
        {
            Reason = reason;
            Delta = delta;
        }
    }
}
