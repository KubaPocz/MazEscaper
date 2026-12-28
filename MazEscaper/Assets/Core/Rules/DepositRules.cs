namespace Core
{
    /// <summary>
    /// Rola: reguły złóż przy osadzie (GDD 4.6): ile złoża stanowiska odsłania zmapowanie strefy.
    /// Zmienia: nic. Używane przez: DepositSystem.
    /// </summary>
    public static class DepositRules
    {
        // 0, gdy stanowisko nie ma złoża albo w strefie leży co innego.
        public static int GainFrom(GameState state, PositionDefinition position, Sector sector)
        {
            return position.HasDeposit && position.Resource == sector.LootResource && sector.LootRemaining > 0
                ? state.Config.DepositPerSector : 0;
        }
    }
}
