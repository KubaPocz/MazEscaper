using Core;
using Data;
using NUnit.Framework;
using UnityEditor;

namespace Tests
{
    // Treść gry ma dwa źródła: asset (gra w Unity) i GameContent.CreatePrototype (testy i symulacje bez edytora).
    // Ten test pilnuje, żeby się nie rozjechały: zmiana w jednym wymaga zmiany w drugim.
    public class GameContentAssetTests
    {
        private const string AssetPath = "Assets/Data/Content/GameContent.asset";

        private static GameContent LoadAssetContent()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetPath);
            Assert.IsNotNull(asset, "Brak assetu " + AssetPath);
            return asset.ToContent();
        }

        [Test]
        public void ToContent_AssetIsValid()
        {
            Assert.DoesNotThrow(() => LoadAssetContent());
        }

        [Test]
        public void ToContent_TraitsMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Traits.Count, fromAsset.Traits.Count);
            foreach (TraitDefinition expected in prototype.Traits)
            {
                TraitDefinition actual = fromAsset.FindTrait(expected.Id);
                Assert.IsNotNull(actual, "Brak cechy " + expected.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Kind, actual.Kind, expected.Id);
                Assert.AreEqual(expected.CarePipBonus, actual.CarePipBonus, expected.Id);
                Assert.AreEqual(expected.FoodPipBonus, actual.FoodPipBonus, expected.Id);
                Assert.AreEqual(expected.WaterPipBonus, actual.WaterPipBonus, expected.Id);
                Assert.AreEqual(expected.ConsumptionReduction, actual.ConsumptionReduction, expected.Id);
                Assert.AreEqual(expected.WorkshopUpgradeSlots, actual.WorkshopUpgradeSlots, expected.Id);
            }
        }

        // Kolejność stanowisk ma znaczenie: w tej kolejności stoją kolumny ekranu przydziału.
        [Test]
        public void ToContent_PositionsMatchPrototypeInOrder()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Positions.Count, fromAsset.Positions.Count);
            for (int i = 0; i < prototype.Positions.Count; i++)
            {
                PositionDefinition expected = prototype.Positions[i];
                PositionDefinition actual = fromAsset.Positions[i];
                Assert.AreEqual(expected.Id, actual.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Resource, actual.Resource, expected.Id);
                Assert.AreEqual(expected.DiceLimitPerDay, actual.DiceLimitPerDay, expected.Id);
                Assert.AreEqual(expected.UnitsPerPip, actual.UnitsPerPip, expected.Id);
                Assert.AreEqual(expected.UpkeepResource, actual.UpkeepResource, expected.Id);
                Assert.AreEqual(expected.UpkeepAmount, actual.UpkeepAmount, expected.Id);
                Assert.AreEqual(expected.UnitsWithoutUpkeep, actual.UnitsWithoutUpkeep, expected.Id);
                Assert.AreEqual(expected.PairBonus, actual.PairBonus, expected.Id);
                Assert.AreEqual(expected.HighDieMin, actual.HighDieMin, expected.Id);
                Assert.AreEqual(expected.HighDieBonus, actual.HighDieBonus, expected.Id);
                Assert.AreEqual(expected.HasDeposit, actual.HasDeposit, expected.Id);
                Assert.AreEqual(expected.RiskStatusId, actual.RiskStatusId, expected.Id);
            }
        }

        [Test]
        public void ToContent_StatusesMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Statuses.Count, fromAsset.Statuses.Count);
            foreach (StatusDefinition expected in prototype.Statuses)
            {
                StatusDefinition actual = fromAsset.FindStatus(expected.Id);
                Assert.IsNotNull(actual, "Brak statusu " + expected.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.IsNegative, actual.IsNegative, expected.Id);
                Assert.AreEqual(expected.DicePenalty, actual.DicePenalty, expected.Id);
                Assert.AreEqual(expected.DurationDays, actual.DurationDays, expected.Id);
                Assert.AreEqual(expected.DurationMaxDays, actual.DurationMaxDays, expected.Id);
                Assert.AreEqual(expected.RestDaysToRemove, actual.RestDaysToRemove, expected.Id);
                Assert.AreEqual(expected.BlocksAllWork, actual.BlocksAllWork, expected.Id);
                Assert.AreEqual(expected.PipBonus, actual.PipBonus, expected.Id);
                Assert.AreEqual(expected.PipPenalty, actual.PipPenalty, expected.Id);
                Assert.AreEqual(expected.Rerolls, actual.Rerolls, expected.Id);
                Assert.AreEqual(expected.NegativeChancePercent, actual.NegativeChancePercent, expected.Id);
                Assert.AreEqual(expected.GrantsProtection, actual.GrantsProtection, expected.Id);
                Assert.AreEqual(expected.RestShortensDays, actual.RestShortensDays, expected.Id);
                Assert.AreEqual(expected.BlocksExpedition, actual.BlocksExpedition, expected.Id);
                Assert.AreEqual(expected.CareShortensDays, actual.CareShortensDays, expected.Id);
                Assert.AreEqual(expected.RequiresCare, actual.RequiresCare, expected.Id);
                Assert.AreEqual(expected.LeadsToStatusId, actual.LeadsToStatusId, expected.Id);
                Assert.AreEqual(expected.LeadsAfterDays, actual.LeadsAfterDays, expected.Id);
                Assert.AreEqual(expected.CausesStatusId, actual.CausesStatusId, expected.Id);
                Assert.AreEqual(expected.CausesChancePercent, actual.CausesChancePercent, expected.Id);
                Assert.AreEqual(expected.BlocksWorkWithTarget, actual.BlocksWorkWithTarget, expected.Id);
                Assert.AreEqual(expected.FamilyId, actual.FamilyId, expected.Id);
                Assert.AreEqual(expected.Level, actual.Level, expected.Id);
                Assert.AreEqual(expected.Description, actual.Description, expected.Id);
                CollectionAssert.AreEqual(expected.BlockedPositionIds, actual.BlockedPositionIds, expected.Id);
            }
        }

        [Test]
        public void ToContent_ActionsMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Actions.Count, fromAsset.Actions.Count);
            foreach (ActionDefinition expected in prototype.Actions)
            {
                ActionDefinition actual = fromAsset.FindAction(expected.Id);
                Assert.IsNotNull(actual, "Brak czynności " + expected.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.DiceLimitPerDay, actual.DiceLimitPerDay, expected.Id);
                Assert.AreEqual(expected.CostResource, actual.CostResource, expected.Id);
                Assert.AreEqual(expected.CostPerDie, actual.CostPerDie, expected.Id);
                Assert.AreEqual(expected.MinDieValue, actual.MinDieValue, expected.Id);
                Assert.AreEqual(expected.StressRelief, actual.StressRelief, expected.Id);
                Assert.AreEqual(expected.AvailableDuringEventId, actual.AvailableDuringEventId, expected.Id);
                Assert.AreEqual(expected.Kind, actual.Kind, expected.Id);
            }
        }

        [Test]
        public void ToContent_SettlementUpgradesMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.SettlementUpgrades.Count, fromAsset.SettlementUpgrades.Count);
            for (int i = 0; i < prototype.SettlementUpgrades.Count; i++)
            {
                SettlementUpgradeDefinition expected = prototype.SettlementUpgrades[i];
                SettlementUpgradeDefinition actual = fromAsset.SettlementUpgrades[i];
                Assert.AreEqual(expected.Id, actual.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Description, actual.Description, expected.Id);
                Assert.AreEqual(expected.WoodCost, actual.WoodCost, expected.Id);
                Assert.AreEqual(expected.StoneCost, actual.StoneCost, expected.Id);
                Assert.AreEqual(expected.PositionId, actual.PositionId, expected.Id);
                Assert.AreEqual(expected.ThresholdBonus, actual.ThresholdBonus, expected.Id);
                Assert.AreEqual(expected.RestStressRelief, actual.RestStressRelief, expected.Id);
                Assert.AreEqual(expected.RestDaysReduction, actual.RestDaysReduction, expected.Id);
            }
        }

        [Test]
        public void ToContent_ExpeditionEventsMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.ExpeditionEvents.Count, fromAsset.ExpeditionEvents.Count);
            for (int i = 0; i < prototype.ExpeditionEvents.Count; i++)
            {
                ExpeditionEventDefinition expected = prototype.ExpeditionEvents[i];
                ExpeditionEventDefinition actual = fromAsset.ExpeditionEvents[i];
                Assert.AreEqual(expected.Id, actual.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Description, actual.Description, expected.Id);
                Assert.AreEqual(expected.Kind, actual.Kind, expected.Id);
                Assert.AreEqual(expected.Condition, actual.Condition, expected.Id);
                Assert.AreEqual(expected.Weight, actual.Weight, expected.Id);
                Assert.AreEqual(expected.WeightPerThreat, actual.WeightPerThreat, expected.Id);
                Assert.AreEqual(expected.Options.Count, actual.Options.Count, expected.Id);
                for (int j = 0; j < expected.Options.Count; j++)
                {
                    ExpeditionOptionDefinition e = expected.Options[j];
                    ExpeditionOptionDefinition a = actual.Options[j];
                    string where = $"{expected.Id}/{e.Id}";
                    Assert.AreEqual(e.Id, a.Id, where);
                    Assert.AreEqual(e.Label, a.Label, where);
                    Assert.AreEqual(e.Hint, a.Hint, where);
                    Assert.AreEqual(e.Requirement.Kind, a.Requirement.Kind, where);
                    Assert.AreEqual(e.Requirement.Value, a.Requirement.Value, where);
                    Assert.AreEqual(e.TraitId, a.TraitId, where);
                    Assert.AreEqual(e.TraitPips, a.TraitPips, where);
                    Assert.AreEqual(e.MinCrew, a.MinCrew, where);
                    Assert.AreEqual(e.NeedsMember, a.NeedsMember, where);
                    Assert.AreEqual(e.Stress, a.Stress, where);
                    Assert.AreEqual(e.ExpertOnly, a.ExpertOnly, where);
                    CollectionAssert.AreEqual(e.EquipmentIds, a.EquipmentIds, where);
                    Assert.AreEqual(e.UpgradePartId, a.UpgradePartId, where);
                    AssertEffect(e.Effect, a.Effect, where);
                }
            }
        }

        private static void AssertEffect(ExpeditionEffect expected, ExpeditionEffect actual, string where)
        {
            Assert.AreEqual(expected.Text, actual.Text, where);
            Assert.AreEqual(expected.TimeCost, actual.TimeCost, where);
            Assert.AreEqual(expected.WoundsMember, actual.WoundsMember, where);
            Assert.AreEqual(expected.WorsensWound, actual.WorsensWound, where);
            Assert.AreEqual(expected.BonusLootPercent, actual.BonusLootPercent, where);
            Assert.AreEqual(expected.TurnBack, actual.TurnBack, where);
            Assert.AreEqual(expected.StaysNight, actual.StaysNight, where);
            Assert.AreEqual(expected.FindResource, actual.FindResource, where);
            Assert.AreEqual(expected.FindAmount, actual.FindAmount, where);
            Assert.AreEqual(expected.FindParts, actual.FindParts, where);
            Assert.AreEqual(expected.GivesClue, actual.GivesClue, where);
            Assert.AreEqual(expected.TakesElement, actual.TakesElement, where);
            Assert.AreEqual(expected.SchematicOffer, actual.SchematicOffer, where);
        }

        [Test]
        public void ToContent_EquipmentMatchesPrototypeInOrder()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Equipment.Count, fromAsset.Equipment.Count);
            for (int i = 0; i < prototype.Equipment.Count; i++)
            {
                EquipmentDefinition expected = prototype.Equipment[i];
                EquipmentDefinition actual = fromAsset.Equipment[i];
                Assert.AreEqual(expected.Id, actual.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Description, actual.Description, expected.Id);
                Assert.AreEqual(expected.ExtraTime, actual.ExtraTime, expected.Id);
                CollectionAssert.AreEqual(expected.RecipePartIds, actual.RecipePartIds, expected.Id);
                CollectionAssert.AreEqual(expected.UpgradePartIds, actual.UpgradePartIds, expected.Id);
                Assert.AreEqual(expected.CostResource, actual.CostResource, expected.Id);
                Assert.AreEqual(expected.CostAmount, actual.CostAmount, expected.Id);
                Assert.AreEqual(expected.ScoutsNeighbours, actual.ScoutsNeighbours, expected.Id);
                Assert.AreEqual(expected.StopsWound, actual.StopsWound, expected.Id);
                Assert.AreEqual(expected.NightRest, actual.NightRest, expected.Id);
                Assert.AreEqual(expected.LootPercent, actual.LootPercent, expected.Id);
            }
        }

        [Test]
        public void ToContent_PartsMatchPrototypeInOrder()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Parts.Count, fromAsset.Parts.Count);
            for (int i = 0; i < prototype.Parts.Count; i++)
            {
                PartDefinition expected = prototype.Parts[i];
                PartDefinition actual = fromAsset.Parts[i];
                Assert.AreEqual(expected.Id, actual.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.Description, actual.Description, expected.Id);
                Assert.AreEqual(expected.ExtraUses, actual.ExtraUses, expected.Id);
                Assert.AreEqual(expected.ReturnsRecipePart, actual.ReturnsRecipePart, expected.Id);
                Assert.AreEqual(expected.FreesCrewSlot, actual.FreesCrewSlot, expected.Id);
                Assert.AreEqual(expected.StressReliefPerDay, actual.StressReliefPerDay, expected.Id);
                Assert.AreEqual(expected.ExtraTime, actual.ExtraTime, expected.Id);
                Assert.AreEqual(expected.RevealsSurprises, actual.RevealsSurprises, expected.Id);
            }
        }

        [Test]
        public void ToContent_EventsMatchPrototype()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            Assert.AreEqual(prototype.Events.Count, fromAsset.Events.Count);
            foreach (SettlementEventDefinition expected in prototype.Events)
            {
                SettlementEventDefinition actual = fromAsset.FindEvent(expected.Id);
                Assert.IsNotNull(actual, "Brak wydarzenia " + expected.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.IsNegative, actual.IsNegative, expected.Id);
                Assert.AreEqual(expected.Timing, actual.Timing, expected.Id);
                Assert.AreEqual(expected.Condition, actual.Condition, expected.Id);
                Assert.AreEqual(expected.Weight, actual.Weight, expected.Id);
                Assert.AreEqual(expected.LateWeight, actual.LateWeight, expected.Id);
                Assert.AreEqual(expected.DurationDays, actual.DurationDays, expected.Id);
                Assert.AreEqual(expected.DurationMaxDays, actual.DurationMaxDays, expected.Id);
                Assert.AreEqual(expected.FoodProductionPercent, actual.FoodProductionPercent, expected.Id);
                Assert.AreEqual(expected.WaterProductionPercent, actual.WaterProductionPercent, expected.Id);
                Assert.AreEqual(expected.WaterConsumptionPercent, actual.WaterConsumptionPercent, expected.Id);
                Assert.AreEqual(expected.FoodLossPercent, actual.FoodLossPercent, expected.Id);
                Assert.AreEqual(expected.CounteredFoodLossPercent, actual.CounteredFoodLossPercent, expected.Id);
                Assert.AreEqual(expected.EveningStatusId, actual.EveningStatusId, expected.Id);
                Assert.AreEqual(expected.EveningStatusCount, actual.EveningStatusCount, expected.Id);
                Assert.AreEqual(expected.CounteredStatusCount, actual.CounteredStatusCount, expected.Id);
                Assert.AreEqual(expected.NightStatusId, actual.NightStatusId, expected.Id);
                Assert.AreEqual(expected.NightStatusChancePercent, actual.NightStatusChancePercent, expected.Id);
                Assert.AreEqual(expected.CounterActionId, actual.CounterActionId, expected.Id);
            }
        }

        // Sytuacje, pragnienia i kartki: wszystkie pola naraz, bo to same dane.
        [Test]
        public void ToContent_StoryMatchesPrototypeInOrder()
        {
            var fromAsset = LoadAssetContent();
            var prototype = GameContent.CreatePrototype();

            AssertSameData(prototype.Situations, fromAsset.Situations);
            AssertSameData(prototype.Wishes, fromAsset.Wishes);
            AssertSameData(prototype.Pages, fromAsset.Pages);
        }

        private static void AssertSameData<T>(System.Collections.Generic.IReadOnlyList<T> expected, System.Collections.Generic.IReadOnlyList<T> actual)
        {
            Assert.AreEqual(expected.Count, actual.Count, typeof(T).Name);
            for (int i = 0; i < expected.Count; i++)
            {
                foreach (System.Reflection.PropertyInfo property in typeof(T).GetProperties())
                    Assert.AreEqual(property.GetValue(expected[i]), property.GetValue(actual[i]), $"{typeof(T).Name} {i}: {property.Name}");
            }
        }

        // Systemy szukają tych statusów po id w kodzie; brak w assecie = cicho wyłączony Głód.
        [Test]
        public void ToContent_HasStatusesUsedByCode()
        {
            var content = LoadAssetContent();
            foreach (string id in StatusIds.UsedByCode)
                Assert.IsNotNull(content.FindStatus(id), "Brak statusu " + id);
        }

        [Test]
        public void ToContent_ResidentNamesMatchPrototype()
        {
            CollectionAssert.AreEqual(GameContent.CreatePrototype().ResidentNames, LoadAssetContent().ResidentNames);
        }
    }
}
