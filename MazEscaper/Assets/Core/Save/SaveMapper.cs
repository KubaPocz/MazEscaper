using System;
using System.Collections.Generic;
using System.Globalization;

namespace Core
{
    /// <summary>
    /// Rola: przekłada stan gry na dane zapisu i z powrotem (GDD 10.4). Odczyt odtwarza stan dokładnie:
    /// ta sama gra po wczytaniu daje te same losowania (zapisany stan SeededRandom).
    /// Historia cofania (CommandHistory) nie jest zapisywana: autozapis jest na granicy faz, gdzie jest pusta.
    /// Używane przez: GameController (autozapis i wczytanie), testy.
    /// </summary>
    public static class SaveMapper
    {
        private static readonly ResourceType[] StoreOrder =
        {
            ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone, ResourceType.Parts, ResourceType.Medicine
        };

        // ---------- stan -> zapis ----------

        public static SaveData ToData(GameState state)
        {
            if (!(state.Random is SeededRandom random))
                throw new InvalidOperationException("Zapis wymaga SeededRandom (stan generatora).");

            var data = new SaveData
            {
                Config = state.Config.Clone(),
                Seed = random.Seed,
                RandomState = random.State.ToString(CultureInfo.InvariantCulture),
                Phase = state.Phase,
                CurrentDay = state.CurrentDay,
                ClosingDaysLeft = state.ClosingDaysLeft,
                EscapeElementsFound = state.EscapeElementsFound,
                Outcome = state.Outcome
            };

            foreach (ResourceType type in StoreOrder)
                data.Storehouse.Add(state.Storehouse.Get(type).CurrentAmount);
            foreach (KeyValuePair<string, int> item in state.Equipment.All)
                data.Equipment.Add(new EquipmentData { Id = item.Key, Count = item.Value });
            data.WorkshopItemId = state.WorkshopItemId ?? "";
            data.CraftedItemId = state.CraftedItemId ?? "";
            foreach (Resident resident in state.Residents)
                data.Residents.Add(ToData(resident));
            foreach (ResidentDice dice in state.Dice.All)
                data.Dice.Add(new DiceData { ResidentId = dice.ResidentId, Values = new List<int>(dice.Values), RerollsLeft = dice.RerollsLeft });
            CopyAssignments(state.Assignments, data.Assignments);
            CopyAssignments(state.PreviousAssignments, data.PreviousAssignments);
            foreach (StatusChange change in state.RecentStatusChanges)
            {
                data.RecentStatusChanges.Add(new StatusChangeData
                {
                    ResidentId = change.ResidentId, Kind = change.Kind, StatusId = change.Status.Id,
                    PreviousStatusId = change.PreviousStatus != null ? change.PreviousStatus.Id : "",
                    DaysLeft = change.DaysLeft ?? SaveData.NoValue
                });
            }
            foreach (StressChange change in state.RecentStressChanges)
            {
                data.RecentStressChanges.Add(new StressChangeData
                {
                    ResidentId = change.ResidentId, Before = change.Before, After = change.After,
                    Reasons = new List<StressReason>(change.Reasons)
                });
            }
            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                data.SettlementEvents.Add(new SettlementEventData
                {
                    EventId = settlementEvent.Definition.Id, StartDay = settlementEvent.StartDay, DurationDays = settlementEvent.DurationDays
                });
            }
            foreach (Clue clue in state.Clues)
            {
                data.Clues.Add(new ClueData
                {
                    Day = clue.Day, Goal = clue.Goal, Kind = clue.Kind, ReferenceX = clue.Reference.X, ReferenceY = clue.Reference.Y,
                    Value = clue.Value, FromLandmark = clue.FromLandmark
                });
            }
            foreach (EventLogEntry entry in state.EventLog.Entries)
                data.Log.Add(new LogEntryData { Day = entry.Day, Phase = entry.Phase, Text = entry.Text });

            data.HasReport = state.EveningReport != null;
            if (data.HasReport)
                data.Report = ToData(state.EveningReport);

            data.Labyrinth.Size = state.Labyrinth.Size;
            foreach (Sector sector in state.Labyrinth.All)
            {
                data.Labyrinth.Sectors.Add(new SectorData
                {
                    X = sector.Position.X, Y = sector.Position.Y, IsBase = sector.IsBase, Threat = sector.Threat,
                    LootResource = sector.LootResource, LootRemaining = sector.LootRemaining, State = sector.State,
                    Location = sector.Location, HasEscapeElement = sector.HasEscapeElement, Landmark = sector.Landmark,
                    Passages = new List<Direction>(sector.Passages), HazardIds = new List<string>(sector.HazardIds)
                });
            }

            foreach (Expedition expedition in state.Expeditions)
                data.Expeditions.Add(ToData(expedition));
            foreach (FallenResident fallen in state.Fallen)
                data.Fallen.Add(new FallenData { Id = fallen.Id, Name = fallen.Name, Day = fallen.Day, Cause = fallen.Cause });
            return data;
        }

        private static ResidentData ToData(Resident resident)
        {
            var data = new ResidentData
            {
                Id = resident.Id, Name = resident.Name,
                Experience = resident.Experience, ProtectedUntilDay = resident.ProtectedUntilDay,
                RationReserved = resident.RationReserved, ConsecutiveWorkDays = resident.ConsecutiveWorkDays,
                Stress = resident.Stress
            };
            foreach (TraitDefinition trait in resident.Traits)
                data.TraitIds.Add(trait.Id);
            foreach (ResidentStatus status in resident.Statuses)
            {
                data.Statuses.Add(new StatusData
                {
                    StatusId = status.Definition.Id, DaysLeft = status.DaysLeft ?? SaveData.NoValue,
                    DaysActive = status.DaysActive, RestDays = status.RestDays, TargetId = status.TargetId ?? "",
                    CaredToday = status.CaredToday, UntreatedDays = status.UntreatedDays
                });
            }
            return data;
        }

        private static void CopyAssignments(AssignmentPlan plan, List<AssignmentData> target)
        {
            foreach (Assignment entry in plan.Entries)
                target.Add(new AssignmentData { ResidentId = entry.ResidentId, TargetId = entry.TargetId, DieIndex = entry.DieIndex });
        }

        private static ReportData ToData(EveningReport report)
        {
            return new ReportData
            {
                NeededFood = report.NeededFood, UsedFood = report.UsedFood, SpoiledFood = report.SpoiledFood,
                NeededWater = report.NeededWater, UsedWater = report.UsedWater, ProducedFood = report.ProducedFood,
                ProducedWater = report.ProducedWater, LostFood = report.LostFood, LostWater = report.LostWater,
                HungryResidentIds = new List<int>(report.HungryResidentIds),
                ThirstyResidentIds = new List<int>(report.ThirstyResidentIds)
            };
        }

        private static ExpeditionData ToData(Expedition expedition)
        {
            var data = new ExpeditionData
            {
                Id = expedition.Id, Mission = expedition.Mission, TargetX = expedition.Target.X, TargetY = expedition.Target.Y,
                MemberIds = new List<int>(expedition.MemberIds), DepartureDay = expedition.DepartureDay,
                PlannedReturnDay = expedition.PlannedReturnDay, PlannedTime = expedition.PlannedTime,
                FoodPacked = expedition.FoodPacked, WaterPacked = expedition.WaterPacked,
                ExtraSupplyDay = expedition.ExtraSupplyDay, ReturnDay = expedition.ReturnDay,
                TimeSpent = expedition.TimeSpent, FoodLeft = expedition.FoodLeft, WaterLeft = expedition.WaterLeft,
                EquipmentIds = new List<string>(expedition.EquipmentIds), ExtraTime = expedition.ExtraTime,
                RerollsLeft = expedition.Dice.RerollsLeft,
                CarriesElement = expedition.CarriesElement,
                TurnedBack = expedition.TurnedBack, BonusLootPercent = expedition.BonusLootPercent,
                HasResult = expedition.Result != null
            };
            foreach (PoolDie die in expedition.Dice.Dice)
                data.Dice.Add(new PoolDieData { OwnerId = die.OwnerId ?? SaveData.NoValue, Value = die.Value, Spent = die.Spent });
            foreach (KeyValuePair<ResourceType, int> find in expedition.Finds)
                data.Finds.Add(new FindData { Resource = find.Key, Amount = find.Value });
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                data.Events.Add(new ExpeditionEventData
                {
                    EventId = instance.Definition.Id, Day = instance.Day, SubjectId = instance.SubjectId ?? SaveData.NoValue,
                    ChosenOptionId = instance.Chosen != null ? instance.Chosen.Id : "",
                    Outcome = instance.Outcome ?? "", WoundedId = instance.WoundedId ?? SaveData.NoValue,
                    ActorId = instance.ActorId ?? SaveData.NoValue
                });
            }
            ExpeditionResult result = expedition.Result;
            if (result != null)
            {
                data.Result = new ExpeditionResultData
                {
                    Mapped = result.Mapped, LootResource = result.LootResource, LootFound = result.LootFound,
                    LootStored = result.LootStored, Nights = result.Nights,
                    FoodReturned = result.FoodReturned, WaterReturned = result.WaterReturned, LootBonus = result.LootBonus,
                    TurnedBack = result.TurnedBack, Lost = result.Lost, FoundEscapeElement = result.FoundEscapeElement,
                    Escaped = result.Escaped
                };
            }
            return data;
        }

        // ---------- zapis -> stan ----------

        public static GameState ToState(SaveData data, GameContent content)
        {
            if (data == null)
                throw new SaveFormatException("Pusty zapis.");
            if (data.Version != SaveData.CurrentVersion)
                throw new SaveFormatException($"Nieobslugiwana wersja zapisu: {data.Version}.");
            if (data.Config == null)
                throw new SaveFormatException("Zapis bez configu.");
            if (!ulong.TryParse(data.RandomState, NumberStyles.None, CultureInfo.InvariantCulture, out ulong randomState))
                throw new SaveFormatException("Uszkodzony stan generatora losowego.");

            var random = new SeededRandom(data.Seed) { State = randomState };
            var residents = new List<Resident>();
            foreach (ResidentData resident in data.Residents)
                residents.Add(ToResident(resident, content));

            var state = new GameState(data.Config, random, content, ToLabyrinth(data.Labyrinth, content), residents)
            {
                Phase = data.Phase,
                CurrentDay = data.CurrentDay,
                ClosingDaysLeft = data.ClosingDaysLeft,
                EscapeElementsFound = data.EscapeElementsFound,
                Outcome = data.Outcome
            };

            if (data.Storehouse.Count != StoreOrder.Length)
                throw new SaveFormatException("Zla liczba zasobow w zapisie.");
            for (int i = 0; i < StoreOrder.Length; i++)
                state.Storehouse.Get(StoreOrder[i]).SetAmount(data.Storehouse[i]);

            foreach (EquipmentData item in data.Equipment)
                state.Equipment.Add(Equipment(content, item.Id), item.Count);
            state.WorkshopItemId = data.WorkshopItemId.Length > 0 ? Equipment(content, data.WorkshopItemId) : null;
            state.CraftedItemId = data.CraftedItemId.Length > 0 ? Equipment(content, data.CraftedItemId) : null;
            foreach (DiceData dice in data.Dice)
                state.Dice.Set(dice.ResidentId, dice.Values, dice.RerollsLeft);
            FillAssignments(data.Assignments, state.Assignments);
            FillAssignments(data.PreviousAssignments, state.PreviousAssignments);
            foreach (StatusChangeData change in data.RecentStatusChanges)
            {
                state.RecentStatusChanges.Add(new StatusChange(change.ResidentId, change.Kind, Status(content, change.StatusId),
                    Optional(change.DaysLeft), change.PreviousStatusId.Length > 0 ? Status(content, change.PreviousStatusId) : null));
            }
            foreach (StressChangeData change in data.RecentStressChanges)
                state.RecentStressChanges.Add(new StressChange(change.ResidentId, change.Before, change.After, new List<StressReason>(change.Reasons)));
            foreach (SettlementEventData settlementEvent in data.SettlementEvents)
            {
                SettlementEventDefinition definition = content.FindEvent(settlementEvent.EventId)
                    ?? throw new SaveFormatException($"Nieznane wydarzenie '{settlementEvent.EventId}'.");
                state.SettlementEvents.Add(new SettlementEvent(definition, settlementEvent.StartDay, settlementEvent.DurationDays));
            }
            foreach (ClueData clue in data.Clues)
            {
                state.Clues.Add(new Clue(clue.Day, clue.Goal, clue.Kind, new GridPosition(clue.ReferenceX, clue.ReferenceY),
                    clue.Value, clue.FromLandmark));
            }
            foreach (LogEntryData entry in data.Log)
                state.EventLog.Add(entry.Day, entry.Phase, entry.Text);
            if (data.HasReport)
                state.EveningReport = ToReport(data.Report);
            foreach (ExpeditionData expedition in data.Expeditions)
                state.Expeditions.Add(ToExpedition(expedition, content));
            foreach (FallenData fallen in data.Fallen)
                state.Fallen.Add(new FallenResident(fallen.Id, fallen.Name, fallen.Day, fallen.Cause));
            return state;
        }

        private static Resident ToResident(ResidentData data, GameContent content)
        {
            List<TraitDefinition> traits = data.TraitIds.ConvertAll(id =>
                content.FindTrait(id) ?? throw new SaveFormatException($"Nieznana cecha '{id}'."));
            var resident = new Resident(data.Id, data.Name, traits.ToArray())
            {
                Experience = data.Experience,
                ProtectedUntilDay = data.ProtectedUntilDay,
                RationReserved = data.RationReserved,
                ConsecutiveWorkDays = data.ConsecutiveWorkDays,
                Stress = data.Stress
            };
            foreach (StatusData status in data.Statuses)
            {
                resident.Statuses.Add(new ResidentStatus(Status(content, status.StatusId), Optional(status.DaysLeft),
                    status.TargetId.Length > 0 ? status.TargetId : null)
                {
                    DaysActive = status.DaysActive,
                    RestDays = status.RestDays,
                    CaredToday = status.CaredToday,
                    UntreatedDays = status.UntreatedDays
                });
            }
            return resident;
        }

        private static Labyrinth ToLabyrinth(LabyrinthData data, GameContent content)
        {
            var sectors = new List<Sector>();
            foreach (SectorData sector in data.Sectors)
            {
                var restored = new Sector(new GridPosition(sector.X, sector.Y), sector.IsBase, sector.Threat, sector.LootResource,
                    sector.LootRemaining, sector.State)
                {
                    Location = sector.Location,
                    HasEscapeElement = sector.HasEscapeElement,
                    Landmark = sector.Landmark
                };
                foreach (Direction direction in sector.Passages)
                    restored.AddPassage(direction);
                foreach (string hazardId in sector.HazardIds)
                    restored.HazardIds.Add(FindExpeditionEvent(content, hazardId).Id);
                sectors.Add(restored);
            }
            return new Labyrinth(data.Size, sectors);
        }

        private static void FillAssignments(List<AssignmentData> source, AssignmentPlan plan)
        {
            foreach (AssignmentData entry in source)
                plan.Add(entry.ResidentId, entry.DieIndex, entry.TargetId);
        }

        private static EveningReport ToReport(ReportData data)
        {
            return new EveningReport(data.NeededFood, data.UsedFood, data.SpoiledFood, data.NeededWater, data.UsedWater,
                data.ProducedFood, data.ProducedWater, data.LostFood, data.LostWater,
                new List<int>(data.HungryResidentIds), new List<int>(data.ThirstyResidentIds));
        }

        private static Expedition ToExpedition(ExpeditionData data, GameContent content)
        {
            var expedition = new Expedition(data.Id, data.Mission, new GridPosition(data.TargetX, data.TargetY), data.MemberIds,
                data.DepartureDay, data.PlannedReturnDay, data.PlannedTime, data.FoodPacked, data.WaterPacked,
                data.ExtraSupplyDay, data.EquipmentIds.ConvertAll(id => Equipment(content, id)), data.ExtraTime)
            {
                ReturnDay = data.ReturnDay,
                TimeSpent = data.TimeSpent,
                FoodLeft = data.FoodLeft,
                WaterLeft = data.WaterLeft,
                CarriesElement = data.CarriesElement,
                TurnedBack = data.TurnedBack,
                BonusLootPercent = data.BonusLootPercent
            };
            expedition.Dice.Set(data.Dice.ConvertAll(die => new PoolDie(Optional(die.OwnerId), die.Value, die.Spent)), data.RerollsLeft);
            foreach (FindData find in data.Finds)
                expedition.AddFind(find.Resource, find.Amount);
            foreach (ExpeditionEventData eventData in data.Events)
            {
                ExpeditionEventDefinition definition = FindExpeditionEvent(content, eventData.EventId);
                var instance = new ExpeditionEventInstance(definition, eventData.Day, Optional(eventData.SubjectId));
                if (eventData.ChosenOptionId.Length > 0)
                {
                    ExpeditionOptionDefinition option = definition.FindOption(eventData.ChosenOptionId)
                        ?? throw new SaveFormatException($"Nieznana opcja '{eventData.ChosenOptionId}' w '{eventData.EventId}'.");
                    instance.Resolve(option, eventData.Outcome, Optional(eventData.WoundedId), Optional(eventData.ActorId));
                }
                expedition.Events.Add(instance);
            }
            if (data.HasResult)
            {
                ExpeditionResultData r = data.Result;
                expedition.Result = new ExpeditionResult(r.Mapped, r.LootResource, r.LootFound, r.LootStored, r.Nights,
                    r.FoodReturned, r.WaterReturned, r.LootBonus, r.TurnedBack, r.Lost, r.FoundEscapeElement, r.Escaped);
            }
            return expedition;
        }

        private static ExpeditionEventDefinition FindExpeditionEvent(GameContent content, string id)
        {
            return content.FindExpeditionEvent(id) ?? throw new SaveFormatException($"Nieznane zdarzenie wyprawy '{id}'.");
        }

        // Id przedmiotu, sprawdzone w treści gry.
        private static string Equipment(GameContent content, string id)
        {
            return content.FindEquipment(id) != null ? id : throw new SaveFormatException($"Nieznane wyposazenie '{id}'.");
        }

        private static StatusDefinition Status(GameContent content, string id)
        {
            return content.FindStatus(id) ?? throw new SaveFormatException($"Nieznany status '{id}'.");
        }

        private static int? Optional(int value)
        {
            return value == SaveData.NoValue ? (int?)null : value;
        }
    }
}
