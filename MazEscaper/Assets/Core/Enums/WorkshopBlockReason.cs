namespace Core
{
    /// <summary>
    /// Rola: dlaczego nie można wybrać tego do zrobienia w Warsztacie (WorkshopRules.BlockReason). None = można.
    /// Kolejność wartości to kolejność sprawdzania.
    /// </summary>
    public enum WorkshopBlockReason
    {
        None,
        NotDayPhase,
        UnknownItem,
        NoSchematic,
        RepairNotNeeded,
        WrongRepairPart,
        PartMissing,
        UpgradeDoesNotFit,
        UpgradeRepeated,
        NoSparePart,
        NoFreeSlot,
        WrongReturnPart,
        NotEnoughMaterial
    }
}
