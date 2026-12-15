namespace Core
{
    /// <summary>
    /// Rola: skutek wybranej opcji (albo jej porażki) w zdarzeniu na wyprawie, jako dane (GDD 7.4, kolumna "Efekt").
    /// TimeCost: zmiana czasu misji (ujemny = oszczędność, np. skrót). WoundsMember: losowy członek ekipy dostaje Ranny.
    /// WorsensWound: ranny w ekipie przechodzi w Ciężko ranny. BonusLootPercent: więcej łupu przy zbieraniu.
    /// TurnBack: misja przerwana (bez mapowania i łupu). StaysNight: ekipa nocuje, wraca dzień później.
    /// Text: co się stało (dziennik i raport); {name} zastępuje imię rannego.
    /// </summary>
    public class ExpeditionEffect
    {
        public int TimeCost { get; }
        public bool WoundsMember { get; }
        public bool WorsensWound { get; }
        public int BonusLootPercent { get; }
        public bool TurnBack { get; }
        public bool StaysNight { get; }
        public string Text { get; }

        public ExpeditionEffect(string text, int timeCost = 0, bool woundsMember = false, bool worsensWound = false,
            int bonusLootPercent = 0, bool turnBack = false, bool staysNight = false)
        {
            Text = text ?? "";
            TimeCost = timeCost;
            WoundsMember = woundsMember;
            WorsensWound = worsensWound;
            BonusLootPercent = bonusLootPercent;
            TurnBack = turnBack;
            StaysNight = staysNight;
        }
    }
}
