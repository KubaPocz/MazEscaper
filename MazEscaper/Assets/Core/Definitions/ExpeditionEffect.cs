namespace Core
{
    /// <summary>
    /// Rola: skutek wybranej opcji w zdarzeniu na wyprawie, jako dane (GDD 7.4, kolumna "Efekt").
    /// TimeCost: zmiana czasu misji (ujemny = oszczędność, np. skrót). WoundsMember: losowy członek ekipy dostaje Ranny.
    /// WorsensWound: ranny w ekipie przechodzi w Ciężko ranny. BonusLootPercent: więcej łupu przy zbieraniu.
    /// TurnBack: misja przerwana (bez mapowania i łupu). StaysNight: ekipa nocuje, wraca dzień później.
    /// FindResource/FindAmount: ekipa znalazła surowiec (sterta drewna, źródło), przynosi go do magazynu po powrocie.
    /// FindParts: znalezione losowe części z rodzajów tej gry (rozbrojona pułapka); {part} w tekście zastępują ich nazwy.
    /// GivesClue: ślad (GDD 7.4) daje wskazówkę o położeniu Komory albo Wyjścia (ClueSystem).
    /// SchematicOffer: ekipa zabiera pierwszy (1) albo drugi (2) schemat ze Skrytki rzemieślnika; {schematic} w tekście
    /// i w nazwie opcji zastępuje jego nazwa (0: skutek bez schematu).
    /// Text: co się stało (dziennik i raport); {name} zastępuje imię rannego, a bez rannego osoby, która się tym zajęła.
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
        public int FindParts { get; }
        public bool GivesClue { get; }
        public bool TakesElement { get; }
        public int SchematicOffer { get; }
        public string Text { get; }

        public ExpeditionEffect(string text, int timeCost = 0, bool woundsMember = false, bool worsensWound = false,
            int bonusLootPercent = 0, bool turnBack = false, bool staysNight = false, ResourceType? findResource = null,
            int findAmount = 0, bool givesClue = false,
            bool takesElement = false, int findParts = 0, int schematicOffer = 0)
        {
            if (schematicOffer < 0 || schematicOffer > SchematicRules.OffersPerStash)
                throw new System.ArgumentException("Skutek: nie ma takiego schematu w skrytce.");
            if (findParts < 0)
                throw new System.ArgumentException("Skutek: liczba części nie może być ujemna.");
            if (findResource.HasValue != (findAmount > 0) || findAmount < 0)
                throw new System.ArgumentException("Skutek: znalezisko wymaga surowca i ilości większej od zera.");
            Text = text ?? "";
            TimeCost = timeCost;
            WoundsMember = woundsMember;
            WorsensWound = worsensWound;
            BonusLootPercent = bonusLootPercent;
            TurnBack = turnBack;
            StaysNight = staysNight;
            FindResource = findResource;
            FindAmount = findAmount;
            FindParts = findParts;
            GivesClue = givesClue;
            TakesElement = takesElement;
            SchematicOffer = schematicOffer;
        }
    }
}
