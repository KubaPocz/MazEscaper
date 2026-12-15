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
                Assert.AreEqual(expected.Domain, actual.Domain, expected.Id);
                Assert.AreEqual(expected.FoodProductionPercent, actual.FoodProductionPercent, expected.Id);
                Assert.AreEqual(expected.WaterProductionPercent, actual.WaterProductionPercent, expected.Id);
                Assert.AreEqual(expected.ConsumptionPercent, actual.ConsumptionPercent, expected.Id);
                Assert.AreEqual(expected.ExpeditionAccidentPercent, actual.ExpeditionAccidentPercent, expected.Id);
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
                Assert.AreEqual(expected.PointLimitPerDay, actual.PointLimitPerDay, expected.Id);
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
                Assert.AreEqual(expected.ApPenalty, actual.ApPenalty, expected.Id);
                Assert.AreEqual(expected.DurationDays, actual.DurationDays, expected.Id);
                Assert.AreEqual(expected.DurationMaxDays, actual.DurationMaxDays, expected.Id);
                Assert.AreEqual(expected.RestDaysToRemove, actual.RestDaysToRemove, expected.Id);
                Assert.AreEqual(expected.BlocksAllWork, actual.BlocksAllWork, expected.Id);
                Assert.AreEqual(expected.ProductionBonusPercent, actual.ProductionBonusPercent, expected.Id);
                Assert.AreEqual(expected.NegativeChancePercent, actual.NegativeChancePercent, expected.Id);
                Assert.AreEqual(expected.GrantsProtection, actual.GrantsProtection, expected.Id);
                Assert.AreEqual(expected.RestShortensDays, actual.RestShortensDays, expected.Id);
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
                Assert.IsNotNull(actual, "Brak czynnosci " + expected.Id);
                Assert.AreEqual(expected.Name, actual.Name, expected.Id);
                Assert.AreEqual(expected.PointLimitPerDay, actual.PointLimitPerDay, expected.Id);
                Assert.AreEqual(expected.CostResource, actual.CostResource, expected.Id);
                Assert.AreEqual(expected.CostPerPoint, actual.CostPerPoint, expected.Id);
                Assert.AreEqual(expected.AvailableDuringEventId, actual.AvailableDuringEventId, expected.Id);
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
                Assert.AreEqual(expected.DurationDays, actual.DurationDays, expected.Id);
                Assert.AreEqual(expected.DurationMaxDays, actual.DurationMaxDays, expected.Id);
                Assert.AreEqual(expected.FoodProductionPercent, actual.FoodProductionPercent, expected.Id);
                Assert.AreEqual(expected.WaterProductionPercent, actual.WaterProductionPercent, expected.Id);
                Assert.AreEqual(expected.WaterConsumptionPercent, actual.WaterConsumptionPercent, expected.Id);
                Assert.AreEqual(expected.FoodLossPercent, actual.FoodLossPercent, expected.Id);
                Assert.AreEqual(expected.StartStatusId, actual.StartStatusId, expected.Id);
                Assert.AreEqual(expected.StartStatusCount, actual.StartStatusCount, expected.Id);
                Assert.AreEqual(expected.NightStatusId, actual.NightStatusId, expected.Id);
                Assert.AreEqual(expected.NightStatusChancePercent, actual.NightStatusChancePercent, expected.Id);
                Assert.AreEqual(expected.CounterActionId, actual.CounterActionId, expected.Id);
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
