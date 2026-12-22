namespace Core
{
    /// <summary>
    /// Rola: skutek wybranej opcji (albo jej porażki) w zdarzeniu na wyprawie, jako dane (GDD 7.4, kolumna "Efekt").
    /// TimeCost: zmiana czasu misji (ujemny = oszczędność, np. skrót). WoundsMember: losowy członek ekipy dostaje Ranny.
    /// WorsensWound: ranny w ekipie przechodzi w Ciężko ranny. BonusLootPercent: więcej łupu przy zbieraniu.
    /// TurnBack: misja przerwana (bez mapowania i łupu). StaysNight: ekipa nocuje, wraca dzień później.
    /// FindResource/FindAmount: ekipa znalazła surowiec (sterta drewna, źródło), przynosi go do magazynu po powrocie.
    /// FrightensMember: losowy członek ekipy dostaje stres (StressFromPanic). RevealsTrail: ślad (GDD 7.4 Notatka lub ślad) mapuje
    /// następny nieznany sektor na drodze do celu etapu i mówi, w którą stronę on leży.
    /// Text: co się stało (dziennik i raport); {name} zastępuje imię rannego albo przestraszonego.
    /// </summary>
    public class ExpeditionEffect
    {
        public int TimeCost { get; }
        public bool WoundsMember { get; }
        public bool WorsensWound { get; }
        public int BonusLootPercent { get; }
        public bool TurnBack { get; }
        public bool StaysNight { get; }
        public ResourceType? FindResource { get; }
        public int FindAmount { get; }
        public bool FrightensMember { get; }
        public bool RevealsTrail { get; }
        public bool TakesElement { get; }
        public string Text { get; }

        public ExpeditionEffect(string text, int timeCost = 0, bool woundsMember = false, bool worsensWound = false,
            int bonusLootPercent = 0, bool turnBack = false, bool staysNight = false, ResourceType? findResource = null,
            int findAmount = 0, bool frightensMember = false, bool revealsTrail = false,
            bool takesElement = false)
        {
            if (findResource.HasValue != (findAmount > 0) || findAmount < 0)
                throw new System.ArgumentException("Skutek: znalezisko wymaga surowca i ilosci wiekszej od zera.");
            Text = text ?? "";
            TimeCost = timeCost;
            WoundsMember = woundsMember;
            WorsensWound = worsensWound;
            BonusLootPercent = bonusLootPercent;
            TurnBack = turnBack;
            StaysNight = staysNight;
            FindResource = findResource;
            FindAmount = findAmount;
            FrightensMember = frightensMember;
            RevealsTrail = revealsTrail;
            TakesElement = takesElement;
        }
    }
}
