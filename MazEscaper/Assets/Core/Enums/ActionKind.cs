namespace Core
{
    /// <summary>
    /// Rola: rodzaj czynności. EventResponse: działa na całą osadę, także jako odpowiedź na wydarzenie (Ognisko).
    /// Care: opieka nad rannymi (GDD 4.6): dostępna, gdy ktoś w osadzie ma ranę, limit = ranni x koszt opieki.
    /// Talk: rozmowa (TalkRules): uspokaja najbardziej zestresowaną osobę; dostępna, gdy ktoś w osadzie ma stres.
    /// Workshop: Warsztat (GDD 4.10): dowolna kość i cały dzień jednej osoby dają wybrany przedmiot; dostępny, gdy osada ma jakąkolwiek część.
    /// Build: Budowa (GDD 4.2): dowolna kość to jedna z kości pracy; dostępna, gdy osada coś buduje, limit = ile kości jeszcze trzeba.
    /// </summary>
    public enum ActionKind
    {
        EventResponse,
        Care,
        Workshop,
        Talk,
        Build
    }
}
