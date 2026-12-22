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
        // Zapisy w starszych wersjach nie są wczytywane.
        public const int CurrentVersion = 6;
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
        public List<EquipmentData> Equipment = new List<EquipmentData>();
        public string WorkshopItemId = "";
        public string CraftedItemId = "";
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
        public LabyrinthData Labyrinth = new LabyrinthData();
        public List<ExpeditionData> Expeditions = new List<ExpeditionData>();
        public List<FallenData> Fallen = new List<FallenData>();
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
        public int ReferenceX;
        public int ReferenceY;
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
        public List<int> HungryResidentIds = new List<int>();
        public List<int> ThirstyResidentIds = new List<int>();
    }

    [Serializable]
    public class LabyrinthData
    {
        public int Size;
        public List<SectorData> Sectors = new List<SectorData>();
    }

    [Serializable]
    public class SectorData
    {
        public int X;
        public int Y;
        public bool IsBase;
        public ThreatLevel Threat;
        public ResourceType LootResource;
        public int LootRemaining;
        public SectorState State;
        public SectorLocation Location;
        public bool HasEscapeElement;
        public Landmark Landmark;
        public List<string> HazardIds = new List<string>();
        public List<Direction> Passages = new List<Direction>();
    }

    [Serializable]
    public class ExpeditionData
    {
        public int Id;
        public MissionType Mission;
        public int TargetX;
        public int TargetY;
        public List<int> MemberIds = new List<int>();
        public int DepartureDay;
        public int PlannedReturnDay;
        public int PlannedTime;
        public int FoodPacked;
        public int WaterPacked;
        public bool ExtraSupplyDay;
        public List<string> EquipmentIds = new List<string>();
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
        public List<ExpeditionEventData> Events = new List<ExpeditionEventData>();
        public bool HasResult;
        public ExpeditionResultData Result = new ExpeditionResultData();
    }

    [Serializable]
    public class EquipmentData
    {
        public string Id = "";
        public int Count;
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
        public string Outcome = "";
        public int WoundedId = SaveData.NoValue;
        public int ActorId = SaveData.NoValue;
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
