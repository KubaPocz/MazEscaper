namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można przejść do następnej fazy (dzień kończy się dopiero po decyzjach w labiryncie).
    /// </summary>
    public enum PhaseBlockReason
    {
        None,
        GameOver,
        StartingKitNotChosen,
        ExpeditionDecisionPending
    }
}
