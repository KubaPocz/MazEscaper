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
        // Ruchy w magazynie z ostatniego wieczoru, do raportu; null przed pierwszym wieczorem.
        public EveningLedger EveningLedger { get; set; }
        public EventLog EventLog { get; }
        public GameContent Content { get; }
        public List<Resident> Residents { get; }
        // Kości wyrzucone dziś rano (prototyp 2.0, Etap 2) i plan dnia: która kość idzie do którego celu.
        public SettlementDice Dice { get; } = new SettlementDice();
        public AssignmentPlan Assignments { get; } = new AssignmentPlan();
        // Porcja żywności wybrana na dziś (GDD 4.5); Poranek wraca do zwykłej.
        public FoodPortion Portion { get; set; }
        // Ile surowca zostało w złożach przy osadzie, wg id stanowiska (GDD 4.6). Zmienia DepositSystem.
        public DepositStore Deposits { get; }
        // Plan poprzedniego dnia (zapisywany na koniec wieczoru), potrzebny do Wprawy (GDD 5.8).
        public AssignmentPlan PreviousAssignments { get; } = new AssignmentPlan();
        // Zmiany statusów od początku ostatniego wieczoru (raport). Dopisuje StatusSystem, czyści wieczór.
        public List<StatusChange> RecentStatusChanges { get; } = new List<StatusChange>();
        // Wydarzenia w osadzie: trwające, zapowiedziane (start w przyszłości) i wczorajsze (do reguły "nie dzień po dniu").
        public List<SettlementEvent> SettlementEvents { get; } = new List<SettlementEvent>();
        // Części (GDD 4.10): co ma osada i które rodzaje trafiają się w tej grze (losuje PartSystem).
        public PartStore Parts { get; } = new PartStore();
        public List<string> PartKinds { get; } = new List<string>();
        // Komplety części do wyboru na początku gry, podane jako przedmiot, który z nich powstanie. Puste po wyborze.
        public List<string> StartingKits { get; } = new List<string>();
        // Wyposażenie na wyprawy: gotowe sztuki, zlecenie wybrane w oknie Warsztatu (null = nic nie wybrano)
        // i to, co powstało ostatniego wieczoru (raport).
        public EquipmentStore Equipment { get; } = new EquipmentStore();
        public WorkshopOrder WorkshopOrder { get; set; }
        public EquipmentItem CraftedItem { get; set; }
        public string CraftedPartId { get; set; }
        public int? RepairedItemId { get; set; }
        // Sytuacja startowa tej gry (GDD 4.11); null = zwykły start.
        public StartingSituationDefinition Situation { get; }
        // Kartki poprzedniej osady (GDD 8.2) w kolejności znalezienia i kronika ważnych zdarzeń gry (GDD 8.3).
        public List<FoundPage> Pages { get; } = new List<FoundPage>();
        public List<ChronicleEntry> Chronicle { get; } = new List<ChronicleEntry>();
        // Schematy ze Skrytki rzemieślnika (GDD 4.10): osada zna je do końca gry.
        public List<Schematic> Schematics { get; } = new List<Schematic>();
        // Ulepszenia osady (GDD 4.2): id zbudowanych, trwająca budowa (null = nic) i to, co skończono ostatniego wieczoru (raport).
        public List<string> SettlementUpgrades { get; } = new List<string>();
        public Construction Construction { get; set; }
        public string BuiltUpgradeId { get; set; }
        // Labirynt tej rozgrywki (GDD 6.1) i wyprawy: trwające oraz zakończone (raport, historia).
        public Labyrinth Labyrinth { get; }
        public List<Expedition> Expeditions { get; } = new List<Expedition>();
        // Wskazówki o położeniu Komory i Wyjścia, w kolejności znalezienia (dopisuje ClueSystem).
        public List<Clue> Clues { get; } = new List<Clue>();
        // Zamykanie przejść labiryntu (GDD 6.4): zapowiedziane (null = nic) i już zamknięte, od najstarszego.
        public PassageClosing NextClosing { get; set; }
        public List<PassageClosing> ClosedPassages { get; } = new List<PassageClosing>();
        // Zmiany stresu od ostatniego wieczoru (do raportu); czyści EveningPhaseSystem.
        public List<StressChange> RecentStressChanges { get; } = new List<StressChange>();
        public List<FallenResident> Fallen { get; } = new List<FallenResident>();
        // Zamknięcie pętli (GDD 1.6, 6.4, 8.1): dni do zamknięcia labiryntu (łącznie z dzisiejszym),
        // zebrane elementy ucieczki i wynik gry.
        public int ClosingDaysLeft { get; set; }
        public int EscapeElementsFound { get; set; }
        public GameOutcome Outcome { get; set; }

        public bool IsOver
        {
            get { return Outcome != GameOutcome.InProgress; }
        }
        public int ResidentCount { get { return Residents.Count; } }

        // Układ labiryntu ma własny strumień losowości z seeda gry: mapa nie zależy od tego, ile razy
        // losowano wcześniej, a losowania rozgrywki nie zależą od wielkości mapy.
        private const int LabyrinthSeedSalt = 0x4D415A45;
        private const int HazardSeedSalt = 0x48415A44;
        private const int PartSeedSalt = 0x50415254;
        private const int StorySeedSalt = 0x53544F52;

        public GameState(GameConfig config, IRandom random, GameContent content = null, Labyrinth labyrinth = null)
        {
            Config = config;
            Random = random;
            Phase = Phase.Morning;
            CurrentDay = 1;
            Content = content ?? GameContent.CreatePrototype();
            var story = new SeededRandom(random.Seed ^ StorySeedSalt);
            Situation = SituationSystem.Pick(config, Content, story);
            Storehouse = new Storehouse(config, Situation);
            EveningReport = null;
            EveningLedger = null;
            EventLog = new EventLog();
            ClosingDaysLeft = SituationRules.ClosingDays(config, Situation);
            Deposits = new DepositStore(config, Content);
            Residents = ResidentGeneratorSystem.Generate(config.StartingResidentCount, Content, config.MaxResidentsPerTrait, random);
            Labyrinth = labyrinth ?? LabyrinthGenerator.Generate(config, new SeededRandom(random.Seed ^ LabyrinthSeedSalt));
            // Gotowy labirynt (testy) ma tylko te zagrożenia, które mu nadano.
            if (labyrinth == null)
                HazardSystem.RollAll(this, new SeededRandom(random.Seed ^ HazardSeedSalt));
            SituationSystem.AddParts(this);
            PartSystem.Setup(this, new SeededRandom(random.Seed ^ PartSeedSalt));
            SituationSystem.TeachSchematics(this, story);
            WishSystem.Deal(this, story);
            DiceSystem.RollMorning(this);
        }

        // Odtworzenie z zapisu (SaveMapper): mieszkańcy i labirynt są już gotowe, nic nie jest losowane.
        internal GameState(GameConfig config, IRandom random, GameContent content, Labyrinth labyrinth, List<Resident> residents,
            StartingSituationDefinition situation)
        {
            Config = config;
            Random = random;
            Situation = situation;
            Storehouse = new Storehouse(config, situation);
            EventLog = new EventLog();
            Content = content;
            Deposits = new DepositStore(config, content);
            Residents = residents;
            Labyrinth = labyrinth;
        }
    }
}
