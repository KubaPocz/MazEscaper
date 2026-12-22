namespace Core
{
    /// <summary>
    /// Rola: co mówi wskazówka o położeniu celu względem punktu odniesienia (Clue.Value).
    /// Distance: liczba kratek (bez skosów). NorthSouth: -1 na północ, 0 ten sam rząd, 1 na południe.
    /// EastWest: -1 na zachód, 0 ta sama kolumna, 1 na wschód. Border: 1 przy brzegu mapy, 0 w głębi.
    /// </summary>
    public enum ClueKind
    {
        Distance,
        NorthSouth,
        EastWest,
        Border
    }
}
