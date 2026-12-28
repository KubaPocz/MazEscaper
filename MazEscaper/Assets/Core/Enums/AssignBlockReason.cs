namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można położyć kości na cel (AssignmentRules.BlockReason). None = można.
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
        NoFreeDice,
        PositionFull,
        DayOff,
        HasWork,
        ActionUnavailable,
        NotEnoughResources,
        ConflictWithPartner,
        NobodyToTalkTo,
        NoSuchDie,
        DieAlreadyAssigned,
        DieTooLow,
        CraftDay,
        NoWorkshopOrder,
        NeedsCraftsman
    }
}
