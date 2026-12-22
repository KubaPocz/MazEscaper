namespace Core
{
    /// <summary>
    /// Rola: rodzaj zdarzenia na wyprawie (GDD 7.4). Random: losowane przy wymarszu (liczba zależy od misji, bez powtórzeń).
    /// System: zachodzi zawsze, gdy spełniony jest jego warunek (zapada noc, ranny członek ekipy), poza limitem.
    /// </summary>
    public enum ExpeditionEventKind
    {
        Random,
        Nightfall,
        WoundedMember,
        // Ekipa dotarła do Komory mechanizmu z elementem ucieczki: wyjąć go teraz (czas) albo wrócić później.
        MechanismChamber,
        // Ostatnia przeszkoda ucieczki całej osady: zawsze na końcu drogi.
        FinalGate
    }
}
