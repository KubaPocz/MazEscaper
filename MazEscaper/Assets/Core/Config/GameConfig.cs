using System;

namespace Core
{
    /// <summary>
    /// Rola: wszystkie liczby balansu w jednym miejscu (ARCHITECTURE 6). Żadnej magicznej liczby w logice.
    /// Wartości domyślne = wartości z GDD, więc testy i symulacje działają bez Unity.
    /// GameConfig.asset (Data) ma te same pola; po zmianie wartości tutaj zresetuj asset w Inspectorze.
    /// Komentarz: źródło w GDD albo ROBOCZE (liczba ustalona na potrzeby prototypu, do balansu).
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        // ---------- Część 0: setup ----------
        public int DicePerResident = 3; // prototyp 2.0, Etap 2: rano 3 kości k6 (jak dawne 3 PA)
        public int DieFaces = 6; // k6
        public int MissionTimeBudget = 9; // GDD 3.5, ROBOCZE

        // ---------- Część 1: dzień i surowce ----------
        public int FoodPerResidentPerDay = 5; // GDD 4.5, balans z symulacji (przy 4 jedzenia prawie nigdy nie brakowało)
        public int WaterPerResidentPerDay = 5; // GDD 4.5
        public float FoodSpoilageRate = 0.05f; // GDD 4.7 (zaokrąglane w dół)
        public int FoodSpoilageMinStock = 20; // GDD 4.7 (poniżej tego zapasu nic się nie psuje)
        public int FoodWaterStorageCapacity = 150; // GDD 4.1 (Spichlerz i Cysterna powiększają)
        public int WoodStoneStorageCapacity = 100; // ROBOCZE
        public int MedicineStorageCapacity = 100; // ROBOCZE
        public int StartingFood = 60; // GDD 4.1: niewiele ponad 2 dni zużycia przy 5 osobach
        public int StartingWater = 60; // GDD 4.1
        public int StartingWood = 20; // GDD 4.1
        public int StartingStone = 20; // GDD 4.1
        public int StartingMedicine = 0; // GDD 4.1 (tylko z labiryntu)
        // Złoża przy osadzie (GDD 4.6): po wyczerpaniu stanowisko daje DepletedYieldPercent plonu; odnawia je mapowanie sektorów z tym surowcem.
        public int DepositStart = 60;
        public int DepositPerSector = 40;
        public int DepletedYieldPercent = 50;
        // Porcje żywności (GDD 4.5): zwykła to FoodPerResidentPerDay.
        public int ModestPortionFood = 3;
        public int LavishPortionFood = 8;
        public int StressFromModestPortion = 10;
        public int StressReliefLavishPortion = 15;
        public int ForecastHorizonDays = 10; // GDD 4.7
        public int ForecastRedDays = 1; // GDD 4.7: czerwony przy zapasie na 1 dzień lub krócej
        public int ForecastYellowDays = 3; // GDD 4.7: żółty przy 2-3 dniach

        // ---------- Część 2: mieszkańcy i kości ----------
        public int StartingResidentCount = 5; // GDD 13.1 (4-6)
        // Oczko daje tyle surowca, ile mówi stanowisko (UnitsPerPip), a suma oczek od progu daje premię (tylko najwyższy osiągnięty próg). ROBOCZE.
        public YieldThreshold[] YieldThresholds =
        {
            new YieldThreshold(6, 2), new YieldThreshold(12, 5), new YieldThreshold(18, 10), new YieldThreshold(24, 16)
        };
        // Każdy ma cechę osadową i labiryntową; tę samą cechę mają na starcie najwyżej dwie osoby (GDD 5.7).
        public int MaxResidentsPerTrait = 2;

        // ---------- Część 3: statusy i wydarzenia w osadzie ----------
        public float RiskChancePerDie = 0.05f; // GDD 5.8 (uraz nogi, oparzenie)
        public int MaxNegativeStatuses = 2; // GDD 5.8
        public int MaxTotalDicePenalty = 2; // GDD 5.8
        public int MinDiceForAbleResident = 1; // GDD 5.8
        public int ProtectionPeriodDays = 1; // GDD 5.8
        public int FatigueWorkDaysThreshold = 4; // GDD 5.8, ROBOCZE po symulacji (dni pracy z rzędu bez dnia wolnego)
        public int ExhaustionDaysThreshold = 2; // GDD 5.8
        public int SkillMinDice = 3; // GDD 5.8 (Wprawa: tyle kości na tę samą czynność dwa dni z rzędu)
        public int RatsMinFood = 90; // GDD 4.9 (Szczury: od takiego zapasu żywności)
        public int PoisoningSpoiledFoodThreshold = 5; // GDD 4.9 (Zatrucie: tyle zepsutej żywności jednego wieczoru)
        public float DailyEventChance = 0.30f; // GDD 4.9
        public int MaxSettlementEventsPerDay = 1; // GDD 4.9
        public int LateEventsFromDay = 14; // GDD 4.9: od tego dnia wydarzenia losują się z późną wagą (Mroźna noc częściej)

        // ---------- Część 4: ekspedycja ----------
        public int MinCrewSize = 2; // GDD 3.3
        public int MaxCrewSize = 4; // GDD 3.3
        public int ExpeditionFoodPerPersonPerDay = 5; // GDD 3.4 (tyle co w osadzie)
        public int ExpeditionWaterPerPersonPerDay = 5; // GDD 3.4
        public int SearchLocationTimeCost = 2; // GDD 3.5
        public int ExpeditionDurationWithNightDays = 2; // GDD 2.2
        public int MaxActiveExpeditions = 1; // ROBOCZE: jedna wyprawa naraz (prostsze planowanie w prototypie)
        public int TravelTimePerSector = 1; // GDD 3.5 (dojście 1-3), ROBOCZE: 1 za każde przejście znanej drogi
        public int MappingTimeCost = 1; // ROBOCZE: mapowanie szybsze niż przeszukanie
        // ROBOCZE (balans z symulacji, Część 7): Komora losowo w tym zakresie przejść od bazy (najdalszy sektor bywał
        // 8-9 przejść i nawet bot znający labirynt nie zdążał). Ograniczone zasięgiem wyprawy z noclegiem.
        public int ChamberDistanceMin = 4;
        public int ChamberDistanceMax = 6;
        // ROBOCZE (balans z symulacji): Wyjście w trzecim kręgu w tym zakresie przejść od bazy.
        public int ExitDistanceMin = 4;
        public int ExitDistanceMax = 6;
        // ROBOCZE (prototyp 2.0, Etap 1): żaden sektor dalej niż tyle przejść od bazy. Bez tej gwarancji róg mapy
        // potrafił leżeć 8-20 przejść od bazy (partia testowa: zablokowana ćwiartka labiryntu).
        public int MaxSectorDistance = 6;
        public float MazeExtraPassageChance = 0.25f; // GDD 6.1, ROBOCZE: przejścia ponad drzewo (pętle, skróty)
        // Podział okrągłej mapy (GDD 6.1): sektory razem i w pierwszych dwóch kręgach; reszta leży w trzecim.
        public int SectorCount = 24;
        public int FirstRingMin = 4;
        public int FirstRingMax = 5;
        public int SecondRingMin = 7;
        public int SecondRingMax = 8;
        // Duży sektor (GDD 6.1): od tylu procent przeciętnego pola; ma więcej surowca albo części i jedno zagrożenie więcej.
        public int LargeSectorPercent = 150;
        public int LargeSectorLootPercent = 150;
        public int LargeSectorExtraParts = 1;
        public int LargeSectorExtraMedicine = 1;
        public int LargeSectorExtraHazards = 1;
        // Zamykanie przejść (GDD 6.4): najpóźniej od tego dnia, potem co tyle dni jedno.
        public int PassageClosingLatestDay = 18;
        public int PassageClosingInterval = 3;
        // ROBOCZE (Etap 5): punkty orientacyjne w tylu przejściach od bazy; każdy daje wskazówkę o Komorze albo Wyjściu.
        public int LandmarkCount = 5;
        public int LandmarkDistanceMin = 1;
        public int LandmarkDistanceMax = 4;
        public int ThreatDistancePerLevel = 2; // ROBOCZE: +1 poziom zagrożenia co 2 przejścia od bazy
        public float ThreatBumpChance = 0.30f; // ROBOCZE: szansa na sektor o poziom groźniejszy
        public int SectorLootMin = 20; // ROBOCZE
        public int SectorLootMax = 40; // ROBOCZE
        public int LootPerDistance = 10; // ROBOCZE: dalej bogaciej
        public int RareLootMinDistance = 2; // GDD 4.1: części i leki tylko z labiryntu, ROBOCZE: od 2 przejść
        public int RareLootPercent = 60; // ROBOCZE (Etap 4): tyle % sektorów od tej odległości ma części albo leki
        public int PartsPerSectorMin = 3; // GDD 4.10, ROBOCZE: sektor z częściami ma tyle sztuk zamiast surowca
        public int PartsPerSectorMax = 4;
        public int MedicinePerSectorMin = 3; // ROBOCZE: jeden lek to jeden dzień leczenia ciężkiej rany, więc kilka sztuk, nie dziesiątki
        public int MedicinePerSectorMax = 5;
        public int StartingKitChoices = 2; // GDD 4.10: z tylu kompletów części wybiera się jeden na początku gry
        public int PartKindsPerGame = 6; // GDD 4.10: tyle rodzajów części trafia się w jednej grze
        public int MinHazardsAnswered = 4; // GDD 4.10: na tyle rodzajów zagrożeń musi się dać zrobić przedmiot
        public int SchematicUpgradeSlots = 1; // GDD 4.10: dodatkowe miejsce na ulepszenie w przedmiocie ze znanym schematem
        public int SchematicPartWood = 10; // GDD 4.10, ROBOCZE: koszt części robionej według schematu
        public int SchematicPartStone = 10;
        public int WorkshopUpgradeSlots = 1; // GDD 4.10: miejsca na ulepszenia w przedmiocie (Majsterkowicz ma więcej)
        public int ConstructionDice = 3; // GDD 4.2: tyle kości pracy trzeba na jedno ulepszenie osady
        public int GatherPerMemberMin = 6; // ROBOCZE: łup z przeszukania na osobę
        public int GatherPerMemberMax = 10; // ROBOCZE
        public int ExpeditionExperience = 3; // GDD 5.2

        // ---------- Część 5: zdarzenia w wyprawie i śmierć ----------
        // Zdarzenia wyprawy (GDD 7.4) = zapowiedziane zagrożenia sektora + niespodzianki (ślad, znalezisko, rozwidlenie...).
        // Niespodzianek jest tyle, ile mówi misja, więc od niej też zależy, ile osób warto wysłać.
        public int MappingSurprisesMin = 1; // ROBOCZE
        public int MappingSurprisesMax = 1; // ROBOCZE
        public int GatheringSurprisesMin = 1; // ROBOCZE: także Komora
        public int GatheringSurprisesMax = 2; // ROBOCZE
        public int EscapeSurprises = 1; // ROBOCZE: droga całej osady do Wyjścia, na końcu zawsze jeszcze brama
        public int SurprisesPerExtraDay = 1; // ROBOCZE: każdy kolejny dzień w labiryncie
        // Zapowiedziane zagrożenia sektora: im wyższe zagrożenie, tym więcej, więc groźny cel wymaga większej ekipy.
        public int HazardsLowThreat = 1; // ROBOCZE
        public int HazardsMediumThreat = 2; // ROBOCZE
        public int HazardsHighThreat = 3; // ROBOCZE
        public int MaxHazardsPerSector = 3; // GDD 6.1: także w dużym sektorze
        public int CareDicePerPatient = 1; // GDD 4.6
        public int UntreatedDeathDays = 3; // GDD 5.8 (Ciężko ranny)

        // ---------- Stres osadnika w procentach (GDD 5.9). Liczby ROBOCZE. Ile stresu daje zdarzenie w labiryncie, mówi jego opcja ----------
        public int MaxStress = 100;
        public int StressPipPenaltyMin = 50; // od tego stresu gorsze kości
        public int StressPipPenalty = 1; // o tyle oczek mniej na każdej kości
        public int StressFearMin = 80; // od tego stresu Strach: nie idzie na wyprawę
        public int ConflictStressMin = 60; // dwie takie osoby rano w osadzie kłócą się
        public int StressFromShortage = 20; // wieczór bez jedzenia lub wody
        public int StressFromLabyrinthDay = 15; // każdy dzień w labiryncie w najmniejszej ekipie
        public int StressLessPerExtraMember = 5; // o tyle mniej dla każdego za każdą osobę ponad najmniejszą ekipę
        public int StressFromLabyrinthNight = 10; // nocleg w labiryncie
        public int StressFromDangerousNight = 20; // nocleg w sektorze o wysokim zagrożeniu (zamiast zwykłego)
        public int StressFromCompanionDeath = 40; // każdy, kto przeżył towarzysza
        public int StressReliefQuietNight = 5; // noc w osadzie bez braków
        public int StressReliefDayOff = 30; // dzień wolny
        public int StressReliefWish = 30; // GDD 5.10: spełnione pragnienie
        public int WishRerolls = 1; // GDD 5.10: tyle przerzutów dziennie daje na stałe spełnione pragnienie

        // ---------- Część 6: zamknięcie pętli ----------
        public int ClosingCounterDays = 30; // balans z symulacji (Etap 12): prototyp ma jeden etap (GDD 6.4)
        // Losowane na początku gry (GDD 4.11, 5.10). Wyłączone np. w testach, które liczą samą ekonomię.
        public bool HasStartingSituation = true;
        public bool HasWishes = true;
        public int EscapeElementsRequired = 1; // ROBOCZE: jeden etap w prototypie (GDD 8.1: 3-4)

        public GameConfig Clone()
        {
            var copy = (GameConfig)MemberwiseClone();
            copy.YieldThresholds = (YieldThreshold[])YieldThresholds.Clone();
            return copy;
        }
    }
}
