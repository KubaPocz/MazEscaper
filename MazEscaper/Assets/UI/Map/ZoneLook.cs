namespace UI
{
    /// <summary>Rola: jak strefa wygląda na mapie 2D i na makiecie 3D. Wybiera to ZoneLooks.</summary>
    public enum ZoneLook
    {
        Settlement,
        Unknown,
        Known,
        // Nieznana, pasuje do wskazówek o szukanym celu.
        Fitting,
        // Zmapowana, a w niej Komora albo Wyjście.
        Found
    }
}
