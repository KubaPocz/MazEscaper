namespace Core
{
    /// <summary>
    /// Rola: plon całego stanowiska: suma oczek (1 oczko = 1 surowca), premia najwyższego osiągniętego progu
    /// i zmiana z wydarzeń (Susza). NextPips, NextBonus: następny próg (0 = najwyższy już osiągnięty).
    /// Tylko dane. Tworzy: ProductionRules.Station.
    /// </summary>
    public readonly struct StationYield
    {
        public ResourceType Resource { get; }
        public int Pips { get; }
        public int Bonus { get; }
        public int EventBonus { get; }
        public int NextPips { get; }
        public int NextBonus { get; }

        public int Total => Pips + Bonus + EventBonus;
        public bool HasNext => NextPips > 0;
        public int PipsToNext => HasNext ? NextPips - Pips : 0;

        public StationYield(ResourceType resource, int pips, int bonus, int eventBonus, int nextPips, int nextBonus)
        {
            Resource = resource;
            Pips = pips;
            Bonus = bonus;
            EventBonus = eventBonus;
            NextPips = nextPips;
            NextBonus = nextBonus;
        }
    }
}
