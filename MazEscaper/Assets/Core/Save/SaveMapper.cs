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
            ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone, ResourceType.Medicine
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
            foreach (KeyValuePair<string, int> part in state.Parts.All)
                data.Parts.Add(new PartCountData { Id = part.Key, Count = part.Value });
            data.PartKinds.AddRange(state.PartKinds);
            data.StartingKits.AddRange(state.StartingKits);
            data.RepairedItemId = state.RepairedItemId ?? SaveData.NoValue;
            data.SituationId = state.Situation?.Id ?? "";
            foreach (FoundPage page in state.Pages)
            {
                data.Pages.Add(new PageData
                {
                    Landmark = page.Landmark, Day = page.Day, ClueIndex = page.Clue != null ? state.Clues.IndexOf(page.Clue) : SaveData.NoValue,
                    CandidatesBefore = page.CandidatesBefore, CandidatesAfter = page.CandidatesAfter, IsRead = page.IsRead
                });
            }
            foreach (ChronicleEntry entry in state.Chronicle)
                data.Chronicle.Add(new ChronicleData { Day = entry.Day, Kind = entry.Kind, ResidentId = entry.ResidentId ?? SaveData.NoValue, Detail = entry.Detail });
            foreach (EquipmentItem item in state.Equipment.All)
                data.Equipment.Add(ToData(item));
            data.NextEquipmentId = state.Equipment.NextId;
            data.Schematics = ToData(state.Schematics);
            data.CraftedPartId = state.CraftedPartId ?? "";
            data.HasWorkshopOrder = state.WorkshopOrder != null;
            if (data.HasWorkshopOrder)
            {
                data.WorkshopOrder = new WorkshopOrderData
                {
                    EquipmentId = state.WorkshopOrder.EquipmentId ?? "", PartId = state.WorkshopOrder.PartId ?? "",
                    UpgradePartIds = new List<string>(state.WorkshopOrder.UpgradePartIds),
                    ReturnPartId = state.WorkshopOrder.ReturnPartId ?? "",
                    RepairItemId = state.WorkshopOrder.RepairItemId ?? SaveData.NoValue, RepairPartId = state.WorkshopOrder.RepairPartId ?? ""
                };
            }
            data.HasCraftedItem = state.CraftedItem != null;
            if (data.HasCraftedItem)
                data.CraftedItem = ToData(state.CraftedItem);
            data.Portion = state.Portion;
            foreach (KeyValuePair<string, int> deposit in state.Deposits.All)
                data.Deposits.Add(new DepositData { PositionId = deposit.Key, Left = deposit.Value });
            data.SettlementUpgrades.AddRange(state.SettlementUpgrades);
            data.ConstructionUpgradeId = state.Construction?.UpgradeId ?? "";
            data.ConstructionDiceDone = state.Construction?.DiceDone ?? 0;
            data.BuiltUpgradeId = state.BuiltUpgradeId ?? "";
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
                    Day = clue.Day, Goal = clue.Goal, Kind = clue.Kind, Reference = clue.Reference,
                    Value = clue.Value, FromLandmark = clue.FromLandmark
                });
            }
            foreach (EventLogEntry entry in state.EventLog.Entries)
                data.Log.Add(new LogEntryData { Day = entry.Day, Phase = entry.Phase, Text = entry.Text });

            data.HasReport = state.EveningReport != null;
            if (data.HasReport)
                data.Report = ToData(state.EveningReport);
            if (state.EveningLedger != null)
                data.Ledger = ToData(state.EveningLedger);

            if (state.NextClosing != null)
                data.Labyrinth.NextClosing.Add(ToData(state.NextClosing));
            data.Labyrinth.ClosedPassages.AddRange(state.ClosedPassages.ConvertAll(ToData));
            foreach (Sector sector in state.Labyrinth.All)
            {
                data.Labyrinth.Sectors.Add(new SectorData
                {
                    Id = sector.Id, Label = sector.Label, InnerRing = sector.Shape.InnerRing, OuterRing = sector.Shape.OuterRing,
                    StartAngle = sector.Shape.StartAngle, Sweep = sector.Shape.Sweep, IsLarge = sector.IsLarge, Threat = sector.Threat,
                    LootResource = sector.LootResource, LootRemaining = sector.LootRemaining, State = sector.State,
                    PartIds = new List<string>(sector.PartIds), IsScouted = sector.IsScouted,
                    Location = sector.Location, HasEscapeElement = sector.HasEscapeElement, Landmark = sector.Landmark,
                    Passages = new List<int>(sector.Passages), HazardIds = new List<string>(sector.HazardIds)
                });
            }

            foreach (Expedition expedition in state.Expeditions)
                data.Expeditions.Add(ToData(expedition));
            foreach (FallenResident fallen in state.Fallen)
                data.Fallen.Add(new FallenData { Id = fallen.Id, Name = fallen.Name, Day = fallen.Day, Cause = fallen.Cause });
            return data;
        }

        private static EquipmentItemData ToData(EquipmentItem item)
        {
            var data = new EquipmentItemData
            {
                Id = item.Id, EquipmentId = item.Definition.Id, UsesLeft = item.UsesLeft,
                ReturnPartId = item.ReturnPart != null ? item.ReturnPart.Id : ""
            };
            foreach (PartDefinition upgrade in item.Upgrades)
                data.UpgradePartIds.Add(upgrade.Id);
            return data;
        }

        private static ResidentData ToData(Resident resident)
        {
            var data = new ResidentData
            {
                Id = resident.Id, Name = resident.Name,
                Experience = resident.Experience, ProtectedUntilDay = resident.ProtectedUntilDay,
                RationReserved = resident.RationReserved, ConsecutiveWorkDays = resident.ConsecutiveWorkDays,
                Stress = resident.Stress, WishId = resident.Wish?.Definition.Id ?? "",
                WishLandmark = resident.Wish?.Landmark ?? Landmark.None, WishProgress = resident.Wish?.Progress ?? 0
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

        private static LedgerData ToData(EveningLedger ledger)
        {
            var data = new LedgerData();
            foreach (ResourceType resource in EveningLedger.Resources)
                data.Before.Add(ledger.Before(resource));
            foreach (LedgerEntry entry in ledger.Entries)
                data.Entries.Add(new LedgerEntryData { Resource = entry.Resource, Kind = entry.Kind, SourceId = entry.SourceId ?? "", Amount = entry.Amount });
            return data;
        }

        private static ReportData ToData(EveningReport report)
        {
            return new ReportData
            {
                NeededFood = report.NeededFood, UsedFood = report.UsedFood, SpoiledFood = report.SpoiledFood,
                NeededWater = report.NeededWater, UsedWater = report.UsedWater, ProducedFood = report.ProducedFood,
                ProducedWater = report.ProducedWater, LostFood = report.LostFood, LostWater = report.LostWater,
                ProducedWood = report.ProducedWood, ProducedStone = report.ProducedStone, LostWood = report.LostWood,
                LostStone = report.LostStone, EventLostFood = report.EventLostFood, UsedWood = report.UsedWood,
                UsedStone = report.UsedStone, Portion = report.Portion,
                UnsuppliedPositionIds = new List<string>(report.UnsuppliedPositionIds),
                HungryResidentIds = new List<int>(report.HungryResidentIds),
                ThirstyResidentIds = new List<int>(report.ThirstyResidentIds)
            };
        }

        private static ExpeditionData ToData(Expedition expedition)
        {
            var data = new ExpeditionData
            {
                Id = expedition.Id, Mission = expedition.Mission, Target = expedition.Target,
                MemberIds = new List<int>(expedition.MemberIds), DepartureDay = expedition.DepartureDay,
                PlannedReturnDay = expedition.PlannedReturnDay, PlannedTime = expedition.PlannedTime,
                FoodPacked = expedition.FoodPacked, WaterPacked = expedition.WaterPacked,
                ExtraSupplyDay = expedition.ExtraSupplyDay, ReturnDay = expedition.ReturnDay,
                TimeSpent = expedition.TimeSpent, FoodLeft = expedition.FoodLeft, WaterLeft = expedition.WaterLeft,
                ExtraTime = expedition.ExtraTime, PartFinds = new List<string>(expedition.PartFinds),
                SchematicFinds = ToData(expedition.SchematicFinds),
                RerollsLeft = expedition.Dice.RerollsLeft,
                CarriesElement = expedition.CarriesElement,
                TurnedBack = expedition.TurnedBack, BonusLootPercent = expedition.BonusLootPercent,
                HasResult = expedition.Result != null
            };
            foreach (EquipmentItem item in expedition.Items)
                data.Items.Add(ToData(item));
            foreach (ExpeditionEventDefinition foreseen in expedition.Foreseen)
                data.ForeseenEventIds.Add(foreseen.Id);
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
                    ActorId = instance.ActorId ?? SaveData.NoValue,
                    ItemId = instance.ItemId ?? SaveData.NoValue, ByUpgrade = instance.ByUpgrade,
                    Schematics = ToData(instance.Schematics)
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
                    Escaped = result.Escaped, PartIds = new List<string>(result.PartIds),
                    WornOutItemIds = new List<int>(result.WornOutItemIds), Schematics = ToData(result.Schematics),
                    DepositGain = result.DepositGain
                };
            }
            return data;
        }

        private static List<SchematicData> ToData(IEnumerable<Schematic> schematics)
        {
            var data = new List<SchematicData>();
            foreach (Schematic schematic in schematics)
                data.Add(new SchematicData { Kind = schematic.Kind, Id = schematic.Id });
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

            var state = new GameState(data.Config, random, content, ToLabyrinth(data.Labyrinth, content), residents, Situation(content, data.SituationId))
            {
                Phase = PhaseOf(data.Phase),
                CurrentDay = data.CurrentDay,
                ClosingDaysLeft = data.ClosingDaysLeft,
                EscapeElementsFound = data.EscapeElementsFound,
                Outcome = data.Outcome
            };

            // Ulepszenia przed zapasami: powiększają magazyn, więc bez nich nadwyżka by przepadła.
            foreach (string id in data.SettlementUpgrades)
                ConstructionSystem.Install(state, SettlementUpgrade(content, id));
            state.Portion = data.Portion;
            foreach (DepositData deposit in data.Deposits)
            {
                if (!state.Deposits.Left(deposit.PositionId).HasValue)
                    throw new SaveFormatException($"Nieznane zloze '{deposit.PositionId}'.");
                state.Deposits.Set(deposit.PositionId, deposit.Left);
            }

            if (data.Storehouse.Count != StoreOrder.Length)
                throw new SaveFormatException("Zla liczba zasobow w zapisie.");
            for (int i = 0; i < StoreOrder.Length; i++)
                state.Storehouse.Get(StoreOrder[i]).SetAmount(data.Storehouse[i]);

            foreach (PartCountData part in data.Parts)
                state.Parts.Add(Part(content, part.Id).Id, part.Count);
            state.PartKinds.AddRange(data.PartKinds.ConvertAll(id => Part(content, id).Id));
            state.StartingKits.AddRange(data.StartingKits.ConvertAll(id => Equipment(content, id).Id));
            state.RepairedItemId = data.RepairedItemId != SaveData.NoValue ? data.RepairedItemId : (int?)null;
            foreach (EquipmentItemData item in data.Equipment)
                state.Equipment.Add(ToItem(item, content));
            state.Equipment.NextId = data.NextEquipmentId;
            if (data.HasWorkshopOrder)
                state.WorkshopOrder = ToOrder(data.WorkshopOrder, content);
            state.Schematics.AddRange(ToSchematics(data.Schematics, content));
            state.CraftedPartId = OptionalPart(content, data.CraftedPartId)?.Id;
            state.CraftedItem = data.HasCraftedItem ? ToItem(data.CraftedItem, content) : null;
            if (!string.IsNullOrEmpty(data.ConstructionUpgradeId))
                state.Construction = new Construction(SettlementUpgrade(content, data.ConstructionUpgradeId).Id, data.ConstructionDiceDone);
            if (!string.IsNullOrEmpty(data.BuiltUpgradeId))
                state.BuiltUpgradeId = SettlementUpgrade(content, data.BuiltUpgradeId).Id;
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
                state.Clues.Add(new Clue(clue.Day, clue.Goal, clue.Kind, clue.Reference,
                    clue.Value, clue.FromLandmark));
            }
            foreach (PageData page in data.Pages)
                state.Pages.Add(new FoundPage(page.Landmark, page.Day, page.ClueIndex != SaveData.NoValue ? state.Clues[page.ClueIndex] : null,
                    page.CandidatesBefore, page.CandidatesAfter, page.IsRead));
            foreach (ChronicleData entry in data.Chronicle)
                state.Chronicle.Add(new ChronicleEntry(entry.Day, entry.Kind, Optional(entry.ResidentId), entry.Detail));
            foreach (PassageClosingData closing in data.Labyrinth.NextClosing)
                state.NextClosing = ToClosing(closing);
            state.ClosedPassages.AddRange(data.Labyrinth.ClosedPassages.ConvertAll(ToClosing));
            foreach (LogEntryData entry in data.Log)
                state.EventLog.Add(entry.Day, PhaseOf(entry.Phase), entry.Text);
            if (data.HasReport)
                state.EveningReport = ToReport(data.Report);
            if (data.Ledger.Before.Count > 0)
                state.EveningLedger = new EveningLedger(data.Ledger.Before, data.Ledger.Entries.ConvertAll(entry =>
                    new LedgerEntry(entry.Resource, entry.Kind, entry.SourceId.Length > 0 ? entry.SourceId : null, entry.Amount)));
            foreach (ExpeditionData expedition in data.Expeditions)
                state.Expeditions.Add(ToExpedition(expedition, content));
            foreach (FallenData fallen in data.Fallen)
                state.Fallen.Add(new FallenResident(fallen.Id, fallen.Name, fallen.Day, fallen.Cause));
            return state;
        }

        private static StartingSituationDefinition Situation(GameContent content, string id)
        {
            return string.IsNullOrEmpty(id) ? null
                : content.FindSituation(id) ?? throw new SaveFormatException($"Nieznana sytuacja startowa '{id}'.");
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
                Stress = data.Stress,
                Wish = data.WishId.Length > 0
                    ? new ResidentWish(content.FindWish(data.WishId) ?? throw new SaveFormatException($"Nieznane pragnienie '{data.WishId}'."), data.WishLandmark, data.WishProgress)
                    : null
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
                var restored = new Sector(sector.Id, sector.Label,
                    new SectorShape(sector.InnerRing, sector.OuterRing, sector.StartAngle, sector.Sweep), sector.Threat, sector.LootResource,
                    sector.LootRemaining, sector.State, sector.IsLarge)
                {
                    Location = sector.Location,
                    HasEscapeElement = sector.HasEscapeElement,
                    Landmark = sector.Landmark,
                    IsScouted = sector.IsScouted
                };
                restored.PartIds.AddRange(sector.PartIds.ConvertAll(id => Part(content, id).Id));
                foreach (string hazardId in sector.HazardIds)
                    restored.HazardIds.Add(FindExpeditionEvent(content, hazardId).Id);
                sectors.Add(restored);
            }
            var labyrinth = new Labyrinth(sectors);
            foreach (SectorData sector in data.Sectors)
            {
                foreach (int other in sector.Passages)
                    labyrinth.Connect(sector.Id, other);
            }
            return labyrinth;
        }

        private static PassageClosingData ToData(PassageClosing closing)
        {
            return new PassageClosingData { First = closing.Passage.First, Second = closing.Passage.Second, Day = closing.Day };
        }

        private static PassageClosing ToClosing(PassageClosingData data)
        {
            return new PassageClosing(new SectorPair(data.First, data.Second), data.Day);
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
                new List<int>(data.HungryResidentIds), new List<int>(data.ThirstyResidentIds),
                data.ProducedWood, data.ProducedStone, data.LostWood, data.LostStone,
                data.EventLostFood, data.UsedWood, data.UsedStone, data.Portion, new List<string>(data.UnsuppliedPositionIds));
        }

        private static Expedition ToExpedition(ExpeditionData data, GameContent content)
        {
            var expedition = new Expedition(data.Id, data.Mission, data.Target, data.MemberIds,
                data.DepartureDay, data.PlannedReturnDay, data.PlannedTime, data.FoodPacked, data.WaterPacked,
                data.ExtraSupplyDay, data.Items.ConvertAll(item => ToItem(item, content)), data.ExtraTime)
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
            expedition.PartFinds.AddRange(data.PartFinds.ConvertAll(id => Part(content, id).Id));
            expedition.SchematicFinds.AddRange(ToSchematics(data.SchematicFinds, content));
            expedition.Foreseen.AddRange(data.ForeseenEventIds.ConvertAll(id => FindExpeditionEvent(content, id)));
            foreach (ExpeditionEventData eventData in data.Events)
            {
                ExpeditionEventDefinition definition = FindExpeditionEvent(content, eventData.EventId);
                var instance = new ExpeditionEventInstance(definition, eventData.Day, Optional(eventData.SubjectId),
                    ToSchematics(eventData.Schematics, content));
                if (eventData.ChosenOptionId.Length > 0)
                {
                    ExpeditionOptionDefinition option = definition.FindOption(eventData.ChosenOptionId)
                        ?? throw new SaveFormatException($"Nieznana opcja '{eventData.ChosenOptionId}' w '{eventData.EventId}'.");
                    instance.Resolve(option, eventData.Outcome, Optional(eventData.WoundedId), Optional(eventData.ActorId),
                        Optional(eventData.ItemId), eventData.ByUpgrade);
                }
                expedition.Events.Add(instance);
            }
            if (data.HasResult)
            {
                ExpeditionResultData r = data.Result;
                expedition.Result = new ExpeditionResult(r.Mapped, r.LootResource, r.LootFound, r.LootStored, r.Nights,
                    r.FoodReturned, r.WaterReturned, r.LootBonus, r.TurnedBack, r.Lost, r.FoundEscapeElement, r.Escaped,
                    r.PartIds.ConvertAll(id => Part(content, id).Id), r.WornOutItemIds, ToSchematics(r.Schematics, content), r.DepositGain);
            }
            return expedition;
        }

        private static ExpeditionEventDefinition FindExpeditionEvent(GameContent content, string id)
        {
            return content.FindExpeditionEvent(id) ?? throw new SaveFormatException($"Nieznane zdarzenie wyprawy '{id}'.");
        }

        private static SettlementUpgradeDefinition SettlementUpgrade(GameContent content, string id)
        {
            return content.FindSettlementUpgrade(id) ?? throw new SaveFormatException($"Nieznane ulepszenie osady '{id}'.");
        }

        private static WorkshopOrder ToOrder(WorkshopOrderData data, GameContent content)
        {
            if (data.PartId.Length > 0)
                return WorkshopOrder.ForPart(Part(content, data.PartId).Id);
            if (data.RepairItemId != SaveData.NoValue)
                return WorkshopOrder.ForRepair(data.RepairItemId, Part(content, data.RepairPartId).Id);
            return new WorkshopOrder(Equipment(content, data.EquipmentId).Id,
                data.UpgradePartIds.ConvertAll(id => Part(content, id).Id), OptionalPart(content, data.ReturnPartId)?.Id);
        }

        private static List<Schematic> ToSchematics(List<SchematicData> data, GameContent content)
        {
            return data.ConvertAll(schematic => new Schematic(schematic.Kind,
                schematic.Kind == SchematicKind.Item ? Equipment(content, schematic.Id).Id : Part(content, schematic.Id).Id));
        }

        // Id przedmiotu, sprawdzone w treści gry.
        private static EquipmentItem ToItem(EquipmentItemData data, GameContent content)
        {
            return new EquipmentItem(data.Id, Equipment(content, data.EquipmentId), data.UpgradePartIds.ConvertAll(id => Part(content, id)),
                OptionalPart(content, data.ReturnPartId), data.UsesLeft);
        }

        // Dawniej dzień zaczynał się osobną fazą (0); jej rozliczenie było już w zapisie, więc to po prostu dzień.
        private static Phase PhaseOf(Phase saved)
        {
            return saved == Phase.Evening ? Phase.Evening : Phase.Day;
        }

        private static EquipmentDefinition Equipment(GameContent content, string id)
        {
            return content.FindEquipment(id) ?? throw new SaveFormatException($"Nieznane wyposazenie '{id}'.");
        }

        private static PartDefinition Part(GameContent content, string id)
        {
            return content.FindPart(id) ?? throw new SaveFormatException($"Nieznana czesc '{id}'.");
        }

        private static PartDefinition OptionalPart(GameContent content, string id)
        {
            return id.Length > 0 ? Part(content, id) : null;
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
