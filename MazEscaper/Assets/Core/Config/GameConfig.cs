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
        public int MazeSize = 5; // GDD 13.1 (5x5)
        public int MissionTimeBudget = 10; // GDD 3.5

        // ---------- Część 1: dzień i surowce ----------
        public int FoodPerResidentPerDay = 4; // GDD 4.5
        public int WaterPerResidentPerDay = 4; // GDD 4.5
        public float FoodSpoilageRate = 0.05f; // GDD 4.7 (zaokrąglane w dół)
        public int FoodSpoilageMinStock = 20; // GDD 4.7 (poniżej tego zapasu nic się nie psuje)
        public int FoodWaterStorageCapacity = 400; // ROBOCZE: przy 400 próg Zatrucia (GDD 4.9) jest osiągalny
        public int WoodStoneStorageCapacity = 100; // ROBOCZE
        public int PartsStorageCapacity = 100; // ROBOCZE
        public int MedicineStorageCapacity = 100; // ROBOCZE
        public int StartingFood = 80; // ROBOCZE: 4 dni zużycia przy 5 osobach
        public int StartingWater = 80; // ROBOCZE
        public int StartingWood = 40; // ROBOCZE
        public int StartingStone = 20; // ROBOCZE
        public int StartingParts = 0; // GDD 4.1 (tylko z labiryntu)
        public int StartingMedicine = 0; // GDD 4.1 (tylko z labiryntu)
        public int ForecastHorizonDays = 10; // GDD 4.7
        public int ForecastRedDays = 1; // GDD 4.7: czerwony przy zapasie na 1 dzień lub krócej
        public int ForecastYellowDays = 3; // GDD 4.7: żółty przy 2-3 dniach

        // ---------- Część 2: mieszkańcy i kości ----------
        public int StartingResidentCount = 5; // GDD 13.1 (4-6)
        // Plon z jednej kości: podstawa x procent progu oczek (prototyp 2.0, Etap 2). 1-2 oczka: 50%, 3-4: 100%,
        // 5-6: 150%, więc żywność i woda 3 / 6 / 9 (średnio 6, jak dawny 1 PA).
        public int FoodWaterPerDie = 5; // ROBOCZE: podstawa kości 3-4 oczek (1-2: 2, 5-6: 7). 6 przy kościach dawało ślepemu botowi 57%, a ściądze 100%
        public int WoodStonePerDie = 4; // GDD 4.6
        public int DieTierMidMin = 3; // ROBOCZE: od tylu oczek kość daje 100% podstawy
        public int DieTierHighMin = 5; // ROBOCZE: od tylu oczek kość daje DieYieldHighPercent
        public int DieYieldLowPercent = 50; // ROBOCZE
        public int DieYieldHighPercent = 150; // ROBOCZE
        public int MinTraitDomainsAtStart = 3; // GDD 5.7
        public int StartingMorale = 3; // GDD 5.9
        public int MinMorale = 0; // GDD 5.9
        public int MaxMorale = 5; // GDD 5.9

        // ---------- Część 3: statusy i wydarzenia w osadzie ----------
        public float RiskChancePerDie = 0.05f; // GDD 5.8 (uraz nogi, oparzenie)
        public int MaxNegativeStatuses = 2; // GDD 5.8
        public int MaxTotalDicePenalty = 2; // GDD 5.8
        public int MinDiceForAbleResident = 1; // GDD 5.8
        public int ProtectionPeriodDays = 1; // GDD 5.8
        public int FatigueWorkDaysThreshold = 3; // GDD 5.8
        public int ExhaustionDaysThreshold = 2; // GDD 5.8
        public int SkillMinDice = 3; // GDD 5.8 (Wprawa: tyle kości na tę samą czynność dwa dni z rzędu)
        public int RestDicePerResident = 1; // GDD 4.3 (Odpoczynek: 1 kość; więcej nic by nie dało)
        public int RatsFoodFillPercent = 75; // GDD 4.9 (Szczury: "pełny magazyn żywności"), ROBOCZE
        public int PoisoningSpoiledFoodThreshold = 15; // GDD 4.9 (Zatrucie: tyle zepsutej żywności jednego wieczoru)
        public float DailyEventChance = 0.30f; // GDD 4.9
        public int MaxSettlementEventsPerDay = 1; // GDD 4.9
        public int FoodPoisoningSpoiledThreshold = 15; // GDD 4.9 (Zatrucie pokarmowe)

        // ---------- Część 4: ekspedycja ----------
        public int MinCrewSize = 2; // GDD 3.3
        public int MaxCrewSize = 4; // GDD 3.3
        public int ExpeditionFoodPerPersonPerDay = 4; // GDD 3.4
        public int ExpeditionWaterPerPersonPerDay = 4; // GDD 3.4
        public int SearchLocationTimeCost = 2; // GDD 3.5
        public int ExpeditionDurationWithNightDays = 2; // GDD 2.2
        public int MaxActiveExpeditions = 1; // ROBOCZE: jedna wyprawa naraz (prostsze planowanie w prototypie)
        public int TravelTimePerSector = 1; // GDD 3.5 (dojście 1-3), ROBOCZE: 1 za każde przejście znanej drogi
        public int MappingTimeCost = 1; // ROBOCZE: mapowanie szybsze niż przeszukanie
        // ROBOCZE (balans z symulacji, Część 7): Komora losowo w tym zakresie przejść od bazy (najdalszy sektor bywał
        // 8-9 przejść i nawet bot znający labirynt nie zdążał). Ograniczone zasięgiem wyprawy z noclegiem.
        public int ChamberDistanceMin = 5;
        public int ChamberDistanceMax = 6;
        // ROBOCZE (balans z symulacji): Wyjście na brzegu mapy w tym zakresie przejść od bazy (najdalszy brzeg
        // bywał 9 przejść, a drogę do Wyjścia mapuje się dopiero po zdobyciu elementu).
        public int ExitDistanceMin = 5;
        public int ExitDistanceMax = 6;
        // ROBOCZE (prototyp 2.0, Etap 1): żaden sektor dalej niż tyle przejść od bazy. Bez tej gwarancji róg mapy
        // potrafił leżeć 8-20 przejść od bazy (partia testowa: zablokowana ćwiartka labiryntu).
        public int MaxSectorDistance = 6;
        public float MazeExtraPassageChance = 0.35f; // ROBOCZE: przejścia ponad drzewo (pętle, skróty)
        public int ThreatDistancePerLevel = 2; // ROBOCZE: +1 poziom zagrożenia co 2 przejścia od bazy
        public float ThreatBumpChance = 0.30f; // ROBOCZE: szansa na sektor o poziom groźniejszy
        public int SectorLootMin = 20; // ROBOCZE
        public int SectorLootMax = 40; // ROBOCZE
        public int LootPerDistance = 10; // ROBOCZE: dalej bogaciej
        public int RareLootMinDistance = 3; // GDD 4.1: części i leki tylko z labiryntu, ROBOCZE: od 3 przejść
        public int GatherPerMemberMin = 6; // ROBOCZE: łup z przeszukania na osobę
        public int GatherPerMemberMax = 10; // ROBOCZE
        public float AccidentChanceLowThreat = 0.10f; // GDD 6.2 (zgubienie drogi), ROBOCZE
        public float AccidentChanceMediumThreat = 0.20f; // ROBOCZE
        public float AccidentChanceHighThreat = 0.35f; // ROBOCZE
        public int AccidentTimeCost = 3; // GDD 3.5 (czynności nieprzewidziane), ROBOCZE
        public int ExpeditionExperience = 3; // GDD 5.2

        // ---------- Część 5: zdarzenia w wyprawie i śmierć ----------
        public int MinRandomEventsPerExpedition = 1; // GDD 7.4
        public int MaxRandomEventsPerExpedition = 3; // GDD 7.4
        public int CareDicePerPatient = 1; // GDD 4.6
        public int UntreatedDeathDays = 3; // GDD 5.8 (Ciężko ranny)
        public int MoraleLossOnCompanionDeath = 1; // GDD 5.9 (wersja bez przyjaźni)
        public int MoraleLossOnShortage = 1; // GDD 4.5, 5.9: niedobory obniżają morale (wieczór z brakiem w osadzie)
        public int MoraleRecoveryCalmDays = 3; // ROBOCZE: +1 co tyle spokojnych wieczorów, tylko do StartingMorale (GDD 5.9)
        public int MoraleRefusesExpeditions = 0; // GDD 5.9: przy tym morale nikt nie idzie na wyprawę
        public int ConflictMoraleMax = 1; // GDD 5.9: przy morale 0-1 rośnie ryzyko Konfliktu w osadzie
        public int FearLowMoraleMax = 1; // GDD 5.9: przy morale 0-1 szansa na Strach x2
        public int FearHighMoraleMin = 4; // GDD 5.9: przy morale 4-5 szansa na Strach o połowę mniejsza
        public int FearOnCompanionDeathPercent = 40; // ROBOCZE (GDD 5.8: Strach po śmierci towarzysza)
        public int FearOnDangerousNightPercent = 40; // ROBOCZE (GDD 5.8: noc w strefie o wysokim zagrożeniu)
        public float ChanceLevelLowMax = 0.35f; // ROBOCZE: do tego progu "niska"
        public float ChanceLevelHighMin = 0.65f; // ROBOCZE: od tego progu "wysoka"

        // ---------- Część 6: zamknięcie pętli ----------
        public int ClosingCounterDays = 28; // ROBOCZE: prototyp ma jeden etap (GDD 6.4: 40-25)
        public int EscapeElementsRequired = 1; // ROBOCZE: jeden etap w prototypie (GDD 8.1: 3-4)

        public GameConfig Clone()
        {
            return (GameConfig)MemberwiseClone();
        }
    }
}
