namespace Core
{
    /// <summary>
    /// Rola: rodzaj wpisu w kronice gry. W nawiasie znaczenie ChronicleEntry.Detail.
    /// </summary>
    public enum ChronicleKind
    {
        // Ekipa zmapowała strefę (numer sektora).
        Mapped,
        // Nocleg w labiryncie, powrót bez rany / z raną.
        SafeNight,
        HardNight,
        DayOff,
        // Rana albo Ciężka rana (id statusu).
        Wounded,
        // Śmierć (przyczyna).
        Died,
        // Gotowy przedmiot (id przedmiotu).
        ItemMade,
        // Gotowe ulepszenie osady (id ulepszenia).
        UpgradeBuilt,
        // Spełnione pragnienie (id pragnienia).
        WishFulfilled,
        // Wieczór bez pełnej dawki żywności albo wody.
        FoodShortage,
        WaterShortage,
        ElementFound,
        ExitFound,
        PassageClosed
    }
}
