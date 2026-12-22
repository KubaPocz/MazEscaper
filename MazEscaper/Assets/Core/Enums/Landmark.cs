namespace Core
{
    /// <summary>
    /// Rola: punkt orientacyjny w sektorze (prototyp 2.0, Etap 5). Widać go po zmapowaniu; daje wskazówkę
    /// i jest miejscem, od którego wskazówki mierzą położenie celu. Każdy rodzaj występuje najwyżej raz na mapie.
    /// </summary>
    public enum Landmark
    {
        None,
        Spring,
        Collapse,
        Statue,
        Obelisk,
        Camp
    }
}
