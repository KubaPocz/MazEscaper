namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można teraz zacząć budowy ulepszenia osady (None = można). Zwraca: SettlementUpgradeRules.BlockReason.
    /// </summary>
    public enum ConstructionBlockReason
    {
        None,
        UnknownUpgrade,
        AlreadyBuilt,
        InProgress,
        OtherInProgress,
        NotDayPhase,
        NotEnoughResources
    }
}
