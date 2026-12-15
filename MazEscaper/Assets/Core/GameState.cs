using System.Collections.Generic;

namespace Core
{
    public class GameState
    {
        public GameConfig Config { get; }
        public IRandom Random { get; }
        public Phase Phase { get; set; }
        public int CurrentDay { get; set; }
        public Storehouse Storehouse { get;}
        public EveningReport EveningReport { get; set; }
        public EventLog EventLog { get; }
        public GameContent Content { get; }
        public List<Resident> Residents { get; }
        public AssignmentPlan Assignments { get; } = new AssignmentPlan();
        // Plan poprzedniego dnia (zapisywany na koniec wieczoru), potrzebny do Wprawy (GDD 5.8).
        public AssignmentPlan PreviousAssignments { get; } = new AssignmentPlan();
        // Zmiany statusów od początku ostatniego wieczoru (raport). Dopisuje StatusSystem, czyści wieczór.
        public List<StatusChange> RecentStatusChanges { get; } = new List<StatusChange>();
        // Wydarzenia w osadzie: trwające, zapowiedziane (start w przyszłości) i wczorajsze (do reguły "nie dzień po dniu").
        public List<SettlementEvent> SettlementEvents { get; } = new List<SettlementEvent>();
        // Labirynt tej rozgrywki (GDD 6.1) i wyprawy: trwające oraz zakończone (raport, historia).
        public Labyrinth Labyrinth { get; }
        public List<Expedition> Expeditions { get; } = new List<Expedition>();
        // Morale osady (GDD 5.9, wersja najprostsza: spada po śmierci towarzysza) i polegli.
        public int Morale { get; set; }
        public List<FallenResident> Fallen { get; } = new List<FallenResident>();
        public int ResidentCount { get { return Residents.Count; } }

        // Układ labiryntu ma własny strumień losowości z seeda gry: mapa nie zależy od tego, ile razy
        // losowano wcześniej, a losowania rozgrywki nie zależą od wielkości mapy.
        private const int LabyrinthSeedSalt = 0x4D415A45;

        public GameState(GameConfig config, IRandom random, GameContent content = null, Labyrinth labyrinth = null)
        {
            Config = config;
            Random = random;
            Phase = Phase.Morning;
            CurrentDay = 1;
            Storehouse = new Storehouse(config);
            EveningReport = null;
            EventLog = new EventLog();
            Morale = config.StartingMorale;
            Content = content ?? GameContent.CreatePrototype();
            Residents = ResidentGeneratorSystem.Generate(config.StartingResidentCount, Content, random);
            Labyrinth = labyrinth ?? LabyrinthGenerator.Generate(config, new SeededRandom(random.Seed ^ LabyrinthSeedSalt));
        }
    }
}
