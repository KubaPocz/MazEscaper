namespace Core
{
    /// <summary>
    /// Rola: rodzaj czynności. EventResponse: działa na całą osadę, także jako odpowiedź na wydarzenie (Ognisko).
    /// Care: opieka nad rannymi (GDD 4.6): dostępna, gdy ktoś w osadzie ma ranę, limit = ranni x koszt opieki.
    /// Talk: rozmowa (TalkRules): uspokaja najbardziej zestresowaną osobę; dostępna, gdy ktoś w osadzie ma stres.
    /// Workshop: warsztat (prototyp 2.0, Etap 4): kość i części dają przedmiot na wyprawę; dostępny, gdy starcza części.
    /// </summary>
    public enum ActionKind
    {
        EventResponse,
        Care,
        Workshop,
        Talk
    }
}
