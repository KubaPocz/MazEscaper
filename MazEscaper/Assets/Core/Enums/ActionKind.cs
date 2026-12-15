namespace Core
{
    /// <summary>
    /// Rola: rodzaj czynności. EventResponse: odpowiedź na wydarzenie w osadzie (Ognisko przy Mroźnej nocy).
    /// Care: opieka nad rannymi (GDD 4.6): dostępna, gdy ktoś w osadzie ma ranę, limit = ranni x koszt opieki.
    /// </summary>
    public enum ActionKind
    {
        EventResponse,
        Care
    }
}
