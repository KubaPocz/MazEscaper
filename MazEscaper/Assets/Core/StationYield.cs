namespace Core
{
    /// <summary>
    /// Rola: plon całego stanowiska: suma oczek, surowiec z samych oczek (Base = oczka razy wartość oczka), premia najwyższego osiągniętego progu,
    /// premia stanowiska (SpecialBonus: pary na Wyrębie, mocne kości w Kamieniołomie), zmiana z wydarzeń (Susza)
    /// i strata z wyczerpanego złoża (DepletedLoss, liczba dodatnia). NextPips, NextBonus: następny próg (0 = najwyższy już osiągnięty).
    /// Upkeep: ile materiału zużyje stanowisko dziś (0 = nikt tu nie pracuje albo nic nie kosztuje); UpkeepMissing: materiału brakuje, więc plon jest mniejszy.
    /// Tylko dane. Tworzy: ProductionRules.Station.
    /// </summary>
    public readonly struct StationYield
    {
        public ResourceType Resource { get; }
        public int Pips { get; }
        public int Base { get; }
        public int Bonus { get; }
        public int SpecialBonus { get; }
        public int EventBonus { get; }
        public int DepletedLoss { get; }
        // Ile z plonu wydobyto ze złoża z pełną wydajnością (o tyle złoże maleje).
        public int FromDeposit { get; }
        public int NextPips { get; }
        public int NextBonus { get; }
        public int Upkeep { get; }
        public bool UpkeepMissing { get; }

        public int Total => Base + Bonus + SpecialBonus + EventBonus - DepletedLoss;
        public bool HasNext => NextPips > 0;
        public int PipsToNext => HasNext ? NextPips - Pips : 0;

        public StationYield(ResourceType resource, int pips, int baseAmount, int bonus, int specialBonus, int eventBonus,
            int depletedLoss, int fromDeposit, int nextPips, int nextBonus, int upkeep, bool upkeepMissing)
        {
            Resource = resource;
            Pips = pips;
            Base = baseAmount;
            Bonus = bonus;
            SpecialBonus = specialBonus;
            EventBonus = eventBonus;
            DepletedLoss = depletedLoss;
            FromDeposit = fromDeposit;
            NextPips = nextPips;
            NextBonus = nextBonus;
            Upkeep = upkeep;
            UpkeepMissing = upkeepMissing;
        }
    }
}
