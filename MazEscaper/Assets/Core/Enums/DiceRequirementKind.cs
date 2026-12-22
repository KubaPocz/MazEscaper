namespace Core
{
    /// <summary>
    /// Rola: czego opcja w zdarzeniu wyprawy wymaga od kości ekipy (prototyp 2.0, Etap 4).
    /// None: nic (opcja kosztuje czas albo coś innego). Single: jedna kość o wartości co najmniej X.
    /// Sum: dowolne kości o sumie co najmniej X. Pair: dwie równe kości, każda co najmniej X.
    /// </summary>
    public enum DiceRequirementKind
    {
        None,
        Single,
        Sum,
        Pair
    }
}
