using NUnit.Framework;
using Core;

namespace Tests
{
    public class ConsumptionRulesTests
    {
        [Test]
        public void Needed_WithoutTraits_IsFourPerResident()
        {
            var state = TestHelpers.MakeState();

            Assert.AreEqual(20, ConsumptionRules.NeededFood(state));
            Assert.AreEqual(20, ConsumptionRules.NeededWater(state));
        }

        [Test]
        public void Needed_FrugalResident_NeedsThreeInsteadOfFour()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetTrait(state, 0, "frugal");

            Assert.AreEqual(19, ConsumptionRules.NeededFood(state));
            Assert.AreEqual(19, ConsumptionRules.NeededWater(state));
        }

        [Test]
        public void StockAfterProduction_IsClampedToCapacity()
        {
            Assert.AreEqual(104, ConsumptionRules.StockAfterProduction(80, 24, 400));
            Assert.AreEqual(400, ConsumptionRules.StockAfterProduction(395, 24, 400));
        }

        [Test]
        public void FoodAfterDay_ProductionThenUseThenSpoilage()
        {
            var state = TestHelpers.MakeState();

            // 80 + 24 = 104, zużycie 20 -> 84, psucie floor(4.2) = 4 -> 80
            Assert.AreEqual(80, ConsumptionRules.FoodAfterDay(80, 24, 20, 400, state.Config));
        }

        [Test]
        public void SpoiledFood_BoundaryValues()
        {
            var config = TestHelpers.MakeState().Config;

            Assert.AreEqual(0, ConsumptionRules.SpoiledFood(0, config));
            Assert.AreEqual(0, ConsumptionRules.SpoiledFood(19, config));
            Assert.AreEqual(1, ConsumptionRules.SpoiledFood(20, config));
            Assert.AreEqual(5, ConsumptionRules.SpoiledFood(100, config));
            Assert.AreEqual(20, ConsumptionRules.SpoiledFood(400, config));
        }

        // Próg "poniżej 20 nic się nie psuje" (GDD 4.7) musi działać niezależnie od stawki psucia,
        // np. gdy wędzarnia albo wydarzenie ją zmieni. Przy 10% zaokrąglenie samo by go nie dało.
        [TestCase(0.10f, 20, 19, 0)]
        [TestCase(0.10f, 20, 20, 2)]
        [TestCase(0.05f, 50, 49, 0)]
        [TestCase(0.05f, 50, 50, 2)]
        [TestCase(0.05f, 0, 19, 0)]
        [TestCase(0.20f, 0, 5, 1)]
        public void SpoiledFood_RespectsMinStockForAnyRate(float rate, int minStock, int stock, int expected)
        {
            var config = TestHelpers.MakeState().Config;
            config.FoodSpoilageRate = rate;
            config.FoodSpoilageMinStock = minStock;

            Assert.AreEqual(expected, ConsumptionRules.SpoiledFood(stock, config));
        }

        [Test]
        public void FoodAfterDay_RemainderBelowMinStock_DoesNotSpoil()
        {
            var config = TestHelpers.MakeState().Config;
            config.FoodSpoilageRate = 0.10f;

            // 39 - 20 = 19 zostaje, poniżej progu 20: nic się nie psuje mimo stawki 10%.
            Assert.AreEqual(19, ConsumptionRules.FoodAfterDay(39, 0, 20, 400, config));
        }
    }
}
