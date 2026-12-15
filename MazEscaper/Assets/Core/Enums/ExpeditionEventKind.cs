namespace Core
{
    /// <summary>
    /// Rola: rodzaj zdarzenia na wyprawie (GDD 7.4). Random: losowane przy wymarszu (1-3 na wyprawę, bez powtórzeń).
    /// System: zachodzi zawsze, gdy spełniony jest jego warunek (zapada noc, ranny członek ekipy), poza limitem.
    /// </summary>
    public enum ExpeditionEventKind
    {
        Random,
        Nightfall,
        WoundedMember
    }
}
