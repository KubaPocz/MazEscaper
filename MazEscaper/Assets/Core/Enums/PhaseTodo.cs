namespace Core
{
    /// <summary>
    /// Rola: zalecana czynność, której gracz jeszcze nie zrobił w tej fazie (PhaseReadiness). Fazę można
    /// zakończyć mimo to; interfejs ostrzega i pyta o potwierdzenie.
    /// </summary>
    public enum PhaseTodo
    {
        UnspentPoints,
        ExpeditionNotPlanned
    }
}
