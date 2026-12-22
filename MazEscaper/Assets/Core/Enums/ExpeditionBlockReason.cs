namespace Core
{
    /// <summary>
    /// Rola: dlaczego wyprawy nie da się wysłać (ExpeditionRules.Estimate). None = można.
    /// Kolejność wartości to kolejność sprawdzania: najpierw cel, potem ekipa, na końcu zapasy.
    /// </summary>
    public enum ExpeditionBlockReason
    {
        None,
        GameOver,
        NotEveningPhase,
        TooManyExpeditions,
        UnknownTarget,
        TargetIsBase,
        TargetUnreachable,
        AlreadyMapped,
        NotMappedYet,
        NoLootLeft,
        NotAnExit,
        ExitClosed,
        TooFewMembers,
        TooManyMembers,
        MemberUnavailable,
        EquipmentMissing,
        TooFar,
        NotEnoughSupplies
    }
}
