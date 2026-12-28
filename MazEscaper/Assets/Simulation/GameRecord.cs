namespace Simulation
{
    /// <summary>
    /// Rola: wynik jednej rozegranej gry do statystyk balansu (Część 7).
    /// LastDay: dzień, w którym gra się skończyła (albo limit dni). ElementDay: dzień zdobycia elementu ucieczki
    /// (0 = nie zdobyty). HungerDays / ThirstDays: wieczory, w których ktoś nie dostał jedzenia / wody.
    /// FirstShortageDay: pierwszy taki wieczór (0 = nigdy). Wounds: rany ze zdarzeń w wyprawach.
    /// Osobowieczory: ResidentEvenings (wszyscy żywi), DaysOff (dzień wolny), StressSum (suma stresu), FearEvenings (Strach).
    /// Gatherings, ItemsUsed, CrewSum: wyprawy po surowce, zabrane przedmioty i suma osób w ekipach (Etap 4). ItemsMade: przedmioty zrobione w Warsztacie.
    /// TopTwoTrips, CrewTrips: udziały w wyprawach (bez ucieczki) dwóch najczęściej wysyłanych osób i wszystkich.
    /// Upgrades: zbudowane ulepszenia osady.
    /// Conflicts: ile razy dwie osoby się pokłóciły.
    /// </summary>
    public class GameRecord
    {
        public int Seed { get; set; }
        public Core.GameOutcome Outcome { get; set; }
        public bool TimedOut { get; set; }
        public int LastDay { get; set; }
        public int Survivors { get; set; }
        public int Fallen { get; set; }
        public int Expeditions { get; set; }
        public int ExpeditionsLost { get; set; }
        public int Gatherings { get; set; }
        public int ItemsUsed { get; set; }
        public int ItemsMade { get; set; }
        public int CrewSum { get; set; }
        public int TopTwoTrips { get; set; }
        public int CrewTrips { get; set; }
        public int SectorsKnown { get; set; }
        public int ElementDay { get; set; }
        public int HungerDays { get; set; }
        public int ThirstDays { get; set; }
        public int FirstShortageDay { get; set; }
        public int Wounds { get; set; }
        public int ResidentEvenings { get; set; }
        public int DaysOff { get; set; }
        public int StressSum { get; set; }
        public int FearEvenings { get; set; }
        public int Conflicts { get; set; }
        public int Upgrades { get; set; }
        // Ile razy zaczęło się każde wydarzenie w osadzie (id wydarzenia -> liczba).
        public System.Collections.Generic.Dictionary<string, int> Events { get; } = new System.Collections.Generic.Dictionary<string, int>();
        // Id sytuacji startowej (puste = zwykły start) i spełnione pragnienia; WishesDealt: ile osób miało każde z nich.
        public string SituationId { get; set; } = "";
        public System.Collections.Generic.List<string> WishesDealt { get; } = new System.Collections.Generic.List<string>();
        public System.Collections.Generic.List<string> WishesFulfilled { get; } = new System.Collections.Generic.List<string>();
        public int Commands { get; set; }
    }
}
