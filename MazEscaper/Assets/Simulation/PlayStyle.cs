namespace Simulation
{
    /// <summary>
    /// Rola: ostrożność SimpleBota (GDD 9.2 porównuje rozsądnego gracza z ryzykantem).
    /// ReserveDays: na ile dni ma starczyć zapasów po wysłaniu wyprawy. Wound, PerStress, Fear: jak bardzo bot unika ran,
    /// stresu i Strachu w decyzjach w labiryncie (OptionValue; liczby ujemne, ROBOCZE).
    /// </summary>
    public class PlayStyle
    {
        public static readonly PlayStyle Careful = new PlayStyle("rozsadny", 2, -5, -0.12, -4);
        // Zostawia osadzie zapas tylko na jeden dzień i woli ranę od straty czasu.
        public static readonly PlayStyle Risky = new PlayStyle("ryzykant", 1, -1.5, -0.12, -4);

        public string Name { get; }
        public int ReserveDays { get; }
        public double Wound { get; }
        public double PerStress { get; }
        public double Fear { get; }

        public PlayStyle(string name, int reserveDays, double wound, double perStress, double fear)
        {
            Name = name;
            ReserveDays = reserveDays;
            Wound = wound;
            PerStress = perStress;
            Fear = fear;
        }
    }
}
