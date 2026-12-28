namespace Core
{
    /// <summary>
    /// Rola: z czego wynika wpis w księdze wieczoru (EveningLedger). SourceId wpisu mówi dokładniej: stanowisko, czynność albo wydarzenie.
    /// </summary>
    public enum LedgerKind
    {
        Production,
        Overflow,
        Upkeep,
        Consumption,
        Event,
        Spoilage,
        Action,
        Workshop,
        Expedition
    }
}
