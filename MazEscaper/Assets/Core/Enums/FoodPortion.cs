namespace Core
{
    /// <summary>
    /// Rola: porcja żywności całej osady na dany dzień (GDD 4.5). Skromna oszczędza zapas kosztem stresu, obfita odwrotnie.
    /// Nie dotyczy wody ani zapasów wyprawy.
    /// </summary>
    public enum FoodPortion
    {
        Normal,
        Modest,
        Lavish
    }
}
