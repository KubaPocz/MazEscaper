namespace Core
{
    /// <summary>
    /// Rola: dlaczego wyprawy nie da się wysłać (ExpeditionRules.Estimate). None = można.
    /// SettlementIncomplete, SettlementNotReady: ucieczka tylko całą osadą (kogoś brak w planie; ktoś nie może iść).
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
        SettlementIncomplete,
        SettlementNotReady,
        TooFewMembers,
        TooManyMembers,
        MemberUnavailable,
        EquipmentMissing,
        EquipmentRepeated,
        TooMuchEquipment,
        TooFar,
        NotEnoughSupplies
    }
}
