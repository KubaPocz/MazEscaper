namespace UI
{
    /// <summary>Rola: co otwiera kliknięcie miejsca w osadzie. Używane przez: PlaceBadge, GameController.</summary>
    public enum PlaceAction
    {
        None,
        /// <summary>Okienko samego budynku: plon, progi i osoby.</summary>
        Building,
        Workshop,
        Upgrades,
        Labyrinth,
        Decision
    }
}
