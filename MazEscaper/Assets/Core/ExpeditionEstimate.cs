namespace Core
{
    /// <summary>
    /// Rola: co gracz widzi przed wysłaniem wyprawy (GDD 3.5, 10.2): czas misji z rozbiciem, liczba dni,
    /// zapasy z magazynu, szansa wypadku, spodziewany łup i dzień powrotu. Liczy ExpeditionRules.Estimate.
    /// AccidentChance null: zagrożenie celu nieznane (sektor niezmapowany).
    /// Liczby są policzone także przy blokadzie, jeśli cel i droga są znane (pokazujemy, czego brakuje).
    /// </summary>
    public class ExpeditionEstimate
    {
        public ExpeditionBlockReason BlockReason { get; }
        public int TravelTime { get; }
        public int ActionTime { get; }
        public int Budget { get; }
        public int Days { get; }
        public int SupplyDays { get; }
        public int Food { get; }
        public int Water { get; }
        public float? AccidentChance { get; }
        public int LootMin { get; }
        public int LootMax { get; }
        public int DepartureDay { get; }

        // Dojście i powrót kosztują tyle samo (GDD 3.5).
        public int TotalTime
        {
            get { return TravelTime * 2 + ActionTime; }
        }

        public int ReturnDay
        {
            get { return DepartureDay + Days - 1; }
        }

        public bool CanSend
        {
            get { return BlockReason == ExpeditionBlockReason.None; }
        }

        public ExpeditionEstimate(ExpeditionBlockReason blockReason, int travelTime = 0, int actionTime = 0, int budget = 0,
            int days = 0, int supplyDays = 0, int food = 0, int water = 0, float? accidentChance = null,
            int lootMin = 0, int lootMax = 0, int departureDay = 0)
        {
            BlockReason = blockReason;
            TravelTime = travelTime;
            ActionTime = actionTime;
            Budget = budget;
            Days = days;
            SupplyDays = supplyDays;
            Food = food;
            Water = water;
            AccidentChance = accidentChance;
            LootMin = lootMin;
            LootMax = lootMax;
            DepartureDay = departureDay;
        }
    }
}
