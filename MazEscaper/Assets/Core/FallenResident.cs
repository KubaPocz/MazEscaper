namespace Core
{
    /// <summary>
    /// Rola: wpis o zmarłym mieszkańcu (dziennik, raport wieczorny, później ekran końca gry).
    /// </summary>
    public class FallenResident
    {
        public int Id { get; }
        public string Name { get; }
        public int Day { get; }
        public string Cause { get; }

        public FallenResident(int id, string name, int day, string cause)
        {
            Id = id;
            Name = name;
            Day = day;
            Cause = cause;
        }
    }
}
