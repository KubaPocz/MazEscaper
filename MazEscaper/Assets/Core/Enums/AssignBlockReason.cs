namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można dodać punktu (AssignmentRules.BlockReason). None = można.
    /// Kolejność wartości to kolejność sprawdzania: najpierw przyczyny, które gracz musi zobaczyć (status).
    /// </summary>
    public enum AssignBlockReason
    {
        None,
        NotDayPhase,
        UnknownResident,
        OnExpedition,
        UnknownTarget,
        BlockedByStatus,
        NoFreePoints,
        PositionFull,
        RestLimitReached,
        ActionUnavailable,
        NotEnoughResources,
        ConflictWithPartner
    }
}
