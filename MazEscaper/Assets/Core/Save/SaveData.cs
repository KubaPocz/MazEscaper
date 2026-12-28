using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zapis stanu gry jako proste dane (DTO, GDD 10.4): publiczne pola, listy, bez referencji
    /// i bez wartości null w liczbach (NoValue), żeby dało się je zapisać dowolnym serializerem (JsonUtility).
    /// Treść gry (cechy, statusy, zdarzenia) zapisana po id; config w całości, żeby zapis grał się tak samo
    /// po zmianie balansu w assetach. Stan generatora liczb losowych zapisany jako tekst (ulong).
    /// Mapowanie w obie strony: SaveMapper.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        // 2: kości zamiast punktów akcji (prototyp 2.0, Etap 2). 3: stres osadników zamiast morale osady (Etap 3).
        // 4: kości ekipy i wyposażenie (Etap 4).
        // 5: wskazówki i punkty orientacyjne (Etap 5). 6: dwie cechy, stres w procentach, zagrożenia sektorów.
        // 7: rodzaje części, przedmioty jako osobne sztuki z ulepszeniami, zlecenie Warsztatu (Etap 7).
        // 8: schematy i części robione w Warsztacie.
        // 9: ulepszenia osady i budowa.
        // 10: porcja żywności, złoża, raport z materiałem i stratą z wydarzeń (Etap 8).
        // 11: okrągły labirynt (Etap 9). 12: użycia, naprawa i komplety startowe (Etap 10). 13: sytuacja, pragnienia, kartki, kronika (Etap 11).
        // Zapisy w starszych wersjach nie są wczytywane.
        public const int CurrentVersion = 13;
        public const int NoValue = int.MinValue;

        public int Version = CurrentVersion;
        public GameConfig Config;
        public int Seed;
        public string RandomState = "";
        public Phase Phase;
        public int CurrentDay;
        public int ClosingDaysLeft;
        public int EscapeElementsFound;
        public GameOutcome Outcome;
        public List<int> Storehouse = new List<int>();
        public List<PartCountData> Parts = new List<PartCountData>();
        public List<string> PartKinds = new List<string>();
        public List<string> StartingKits = new List<string>();
        public int RepairedItemId = NoValue;
        // Puste: zwykły start.
        public string SituationId = "";
        public List<PageData> Pages = new List<PageData>();
        public List<ChronicleData> Chronicle = new List<ChronicleData>();
        public List<EquipmentItemData> Equipment = new List<EquipmentItemData>();
        public int NextEquipmentId = 1;
        public bool HasWorkshopOrder;
        public WorkshopOrderData WorkshopOrder = new WorkshopOrderData();
        public List<SchematicData> Schematics = new List<SchematicData>();
        public string CraftedPartId = "";
        public bool HasCraftedItem;
        public EquipmentItemData CraftedItem = new EquipmentItemData();
        public FoodPortion Portion;
        public List<DepositData> Deposits = new List<DepositData>();
        public List<string> SettlementUpgrades = new List<string>();
        // Pusty tekst: nic się nie buduje (w ConstructionUpgradeId) albo nic nie skończono (w BuiltUpgradeId).
        public string ConstructionUpgradeId = "";
        public int ConstructionDiceDone;
        public string BuiltUpgradeId = "";
        public List<ResidentData> Residents = new List<ResidentData>();
        public List<DiceData> Dice = new List<DiceData>();
        public List<AssignmentData> Assignments = new List<AssignmentData>();
        public List<AssignmentData> PreviousAssignments = new List<AssignmentData>();
        public List<StatusChangeData> RecentStatusChanges = new List<StatusChangeData>();
        public List<StressChangeData> RecentStressChanges = new List<StressChangeData>();
        public List<SettlementEventData> SettlementEvents = new List<SettlementEventData>();
        public List<ClueData> Clues = new List<ClueData>();
        public List<LogEntryData> Log = new List<LogEntryData>();
        public bool HasReport;
        public ReportData Report = new ReportData();
        public LedgerData Ledger = new LedgerData();
        public LabyrinthData Labyrinth = new LabyrinthData();
        public List<ExpeditionData> Expeditions = new List<ExpeditionData>();
        public List<FallenData> Fallen = new List<FallenData>();
    }

    [Serializable]
    public class PageData
    {
        public Landmark Landmark;
        public int Day;
        // Numer wskazówki na liście Clues; NoValue = kartka nic nie wskazała.
        public int ClueIndex = SaveData.NoValue;
        public int CandidatesBefore;
        public int CandidatesAfter;
        public bool IsRead;
    }

    [Serializable]
    public class ChronicleData
    {
        public int Day;
        public ChronicleKind Kind;
        public int ResidentId = SaveData.NoValue;
        public string Detail = "";
    }

    [Serializable]
    public class DepositData
    {
        public string PositionId = "";
        public int Left;
    }

    [Serializable]
    public class ResidentData
    {
        public int Id;
        public string Name = "";
        public List<string> TraitIds = new List<string>();
        public int Experience;
        public int ProtectedUntilDay;
        public bool RationReserved;
        public int ConsecutiveWorkDays;
        public int Stress;
        // Puste: bez pragnienia.
        public string WishId = "";
        public Landmark WishLandmark;
        public int WishProgress;
        public List<StatusData> Statuses = new List<StatusData>();
    }

    [Serializable]
    public class StatusData
    {
        public string StatusId = "";
        public int DaysLeft = SaveData.NoValue;
        public int DaysActive;
        public int RestDays;
        public string TargetId = "";
        public bool CaredToday;
        public int UntreatedDays;
    }

    [Serializable]
    public class DiceData
    {
        public int ResidentId;
        public List<int> Values = new List<int>();
        public int RerollsLeft;
    }

    [Serializable]
    public class AssignmentData
    {
        public int ResidentId;
        public string TargetId = "";
        public int DieIndex;
    }

    [Serializable]
    public class StressChangeData
    {
        public int ResidentId;
        public int Before;
        public int After;
        public List<StressReason> Reasons = new List<StressReason>();
    }

    [Serializable]
    public class StatusChangeData
    {
        public int ResidentId;
        public StatusChangeKind Kind;
        public string StatusId = "";
        public string PreviousStatusId = "";
        public int DaysLeft = SaveData.NoValue;
    }

    [Serializable]
    public class ClueData
    {
        public int Day;
        public SectorLocation Goal;
        public ClueKind Kind;
        public int Reference;
        public int Value;
        public bool FromLandmark;
    }

    [Serializable]
    public class SettlementEventData
    {
        public string EventId = "";
        public int StartDay;
        public int DurationDays;
    }

    [Serializable]
    public class LogEntryData
    {
        public int Day;
        public Phase Phase;
        public string Text = "";
    }

    [Serializable]
    public class ReportData
    {
        public int NeededFood;
        public int UsedFood;
        public int SpoiledFood;
        public int NeededWater;
        public int UsedWater;
        public int ProducedFood;
        public int ProducedWater;
        public int LostFood;
        public int LostWater;
        public int ProducedWood;
        public int ProducedStone;
        public int LostWood;
        public int LostStone;
        public int EventLostFood;
        public int UsedWood;
        public int UsedStone;
        public FoodPortion Portion;
        public List<string> UnsuppliedPositionIds = new List<string>();
        public List<int> HungryResidentIds = new List<int>();
        public List<int> ThirstyResidentIds = new List<int>();
    }

    [Serializable]
    public class LedgerData
    {
        // Zapasy przed wieczorem w kolejności EveningLedger.Resources; puste, gdy wieczoru jeszcze nie było.
        public List<int> Before = new List<int>();
        public List<LedgerEntryData> Entries = new List<LedgerEntryData>();
    }

    [Serializable]
    public class LedgerEntryData
    {
        public ResourceType Resource;
        public LedgerKind Kind;
        public string SourceId = "";
        public int Amount;
    }

    [Serializable]
    public class LabyrinthData
    {
        public List<SectorData> Sectors = new List<SectorData>();
        // Zapowiedziane zamknięcie przejścia (0 lub 1) i zamknięte.
        public List<PassageClosingData> NextClosing = new List<PassageClosingData>();
        public List<PassageClosingData> ClosedPassages = new List<PassageClosingData>();
    }

    [Serializable]
    public class PassageClosingData
    {
        public int First;
        public int Second;
        public int Day;
    }

    [Serializable]
    public class SectorData
    {
        public int Id;
        public string Label = "";
        public int InnerRing;
        public int OuterRing;
        public int StartAngle;
        public int Sweep;
        public bool IsLarge;
        public ThreatLevel Threat;
        public ResourceType LootResource;
        public int LootRemaining;
        public SectorState State;
        public List<string> PartIds = new List<string>();
        public bool IsScouted;
        public SectorLocation Location;
        public bool HasEscapeElement;
        public Landmark Landmark;
        public List<string> HazardIds = new List<string>();
        public List<int> Passages = new List<int>();
    }

    [Serializable]
    public class ExpeditionData
    {
        public int Id;
        public MissionType Mission;
        public int Target;
        public List<int> MemberIds = new List<int>();
        public int DepartureDay;
        public int PlannedReturnDay;
        public int PlannedTime;
        public int FoodPacked;
        public int WaterPacked;
        public bool ExtraSupplyDay;
        public List<EquipmentItemData> Items = new List<EquipmentItemData>();
        public int ExtraTime;
        public List<PoolDieData> Dice = new List<PoolDieData>();
        public int RerollsLeft;
        public int ReturnDay;
        public int TimeSpent;
        public int FoodLeft;
        public int WaterLeft;
        public bool CarriesElement;
        public bool TurnedBack;
        public int BonusLootPercent;
        public List<FindData> Finds = new List<FindData>();
        public List<string> PartFinds = new List<string>();
        public List<SchematicData> SchematicFinds = new List<SchematicData>();
        public List<string> ForeseenEventIds = new List<string>();
        public List<ExpeditionEventData> Events = new List<ExpeditionEventData>();
        public bool HasResult;
        public ExpeditionResultData Result = new ExpeditionResultData();
    }

    [Serializable]
    public class SchematicData
    {
        public SchematicKind Kind;
        public string Id = "";
    }

    [Serializable]
    public class PartCountData
    {
        public string Id = "";
        public int Count;
    }

    [Serializable]
    public class EquipmentItemData
    {
        public int Id;
        public string EquipmentId = "";
        public List<string> UpgradePartIds = new List<string>();
        public string ReturnPartId = "";
        public int UsesLeft;
    }

    [Serializable]
    public class WorkshopOrderData
    {
        public int RepairItemId = SaveData.NoValue;
        public string RepairPartId = "";
        public string PartId = "";
        public string EquipmentId = "";
        public List<string> UpgradePartIds = new List<string>();
        public string ReturnPartId = "";
    }

    [Serializable]
    public class PoolDieData
    {
        public int OwnerId = SaveData.NoValue;
        public int Value;
        public bool Spent;
    }

    [Serializable]
    public class FindData
    {
        public ResourceType Resource;
        public int Amount;
    }

    [Serializable]
    public class ExpeditionEventData
    {
        public string EventId = "";
        public int Day;
        public int SubjectId = SaveData.NoValue;
        public string ChosenOptionId = "";
        public List<SchematicData> Schematics = new List<SchematicData>();
        public string Outcome = "";
        public int WoundedId = SaveData.NoValue;
        public int ActorId = SaveData.NoValue;
        public int ItemId = SaveData.NoValue;
        public bool ByUpgrade;
    }

    [Serializable]
    public class ExpeditionResultData
    {
        public bool Mapped;
        public ResourceType LootResource;
        public int LootFound;
        public int LootStored;
        public int Nights;
        public int FoodReturned;
        public int WaterReturned;
        public int LootBonus;
        public bool TurnedBack;
        public bool Lost;
        public bool FoundEscapeElement;
        public bool Escaped;
        public List<string> PartIds = new List<string>();
        public List<int> WornOutItemIds = new List<int>();
        public List<SchematicData> Schematics = new List<SchematicData>();
        public int DepositGain;
    }

    [Serializable]
    public class FallenData
    {
        public int Id;
        public string Name = "";
        public int Day;
        public string Cause = "";
    }
}
