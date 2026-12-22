namespace Core
{
    /// <summary>
    /// Rola: rodzaj czynności. EventResponse: odpowiedź na wydarzenie w osadzie (Ognisko przy Mroźnej nocy).
    /// Care: opieka nad rannymi (GDD 4.6): dostępna, gdy ktoś w osadzie ma ranę, limit = ranni x koszt opieki.
    /// Workshop: warsztat (prototyp 2.0, Etap 4): kość i części dają przedmiot na wyprawę; dostępny, gdy starcza części.
    /// </summary>
    public enum ActionKind
    {
        EventResponse,
        Care,
        Workshop
    }
}
