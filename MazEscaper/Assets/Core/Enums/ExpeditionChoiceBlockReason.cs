namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można teraz wybrać opcji w zdarzeniu wyprawy (sprawdzane w tej kolejności).
    /// </summary>
    public enum ExpeditionChoiceBlockReason
    {
        None,
        UnknownExpedition,
        NotDuringDay,
        NoPendingDecision,
        UnknownOption,
        CrewTooSmall,
        EquipmentMissing,
        NobodyCanDoIt,
        MemberNotChosen,
        MemberCannotDoIt,
        InvalidDice,
        DiceNotEnough
    }
}
