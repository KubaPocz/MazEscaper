using NUnit.Framework;
using Core;

namespace Tests
{
    // Plon z kości (prototyp 2.0, Etap 2). Test ustawia FoodWaterPerDie = 8: próg niski 4, średni 8, wysoki 12.
    public class ProductionRulesTests
    {
        private static void AddDice(GameState state, int residentId, string target, int count)
        {
            for (int i = 0; i < count; i++)
                TestHelpers.AddDie(state, residentId, target);
        }

        [Test]
        public void Produced_ThreeMidDiceOnFarm_GiveTwentyFourFood()
        {
            var state = TestHelpers.MakeState();
            AddDice(state, 0, "farm", 3);

            Assert.AreEqual(24, ProductionRules.Produced(state, ResourceType.Food));
            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Water));
        }

        [TestCase(1, 4)]
        [TestCase(2, 4)]
        [TestCase(3, 8)]
        [TestCase(4, 8)]
        [TestCase(5, 12)]
        [TestCase(6, 12)]
        public void Produced_EachDieByItsTier(int value, int expected)
        {
            var state = TestHelpers.MakeState();
            state.Dice.Set(0, new[] { value });
            AddDice(state, 0, "farm", 1);

            Assert.AreEqual(expected, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Produced_Farmer_PipLiftsLowAndMidDice_SixStaysSix()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetTrait(state, 0, "farmer");
            state.Dice.Set(0, new[] { 2, 4, 6 });
            AddDice(state, 0, "farm", 3);

            // 2+1=3 (8), 4+1=5 (12), 6+1 -> 6 (12); bez cechy 4 + 8 + 12 = 24.
            Assert.AreEqual(32, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Produced_Waterbearer_PipOnlyForWater()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetTrait(state, 0, "waterbearer");
            AddDice(state, 0, "farm", 3);
            AddDice(state, 1, "well", 3);
            TestHelpers.SetTrait(state, 1, "waterbearer");

            Assert.AreEqual(24, ProductionRules.Produced(state, ResourceType.Food)); // brak premii przy uprawie
            Assert.AreEqual(36, ProductionRules.Produced(state, ResourceType.Water));
        }

        [Test]
        public void Produced_Sickness_TakesPipFromEveryDie_NotBelowOne()
        {
            var state = TestHelpers.MakeState();
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus("sickness"), false);
            state.Dice.Set(0, new[] { 3, 5, 1 });
            AddDice(state, 0, "farm", 3);

            // 3-1=2 (4), 5-1=4 (8), 1 -> 1 (4).
            Assert.AreEqual(16, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Produced_SumsDiceOfDifferentResidents()
        {
            var state = TestHelpers.MakeState();
            AddDice(state, 0, "farm", 3);
            AddDice(state, 1, "farm", 2);

            Assert.AreEqual(40, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Produced_RestDiceProduceNothing()
        {
            var state = TestHelpers.MakeState();
            AddDice(state, 0, AssignmentPlan.RestId, 3);

            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Food));
            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Water));
        }

        [Test]
        public void DieUnits_PreviewMatchesProductionOfAssignedDie()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            TestHelpers.SetTrait(state, 0, "farmer");
            state.Dice.Set(0, new[] { 2, 5, 3 });
            Resident farmer = state.Residents[0];

            int preview = ProductionRules.DieUnits(state, farmer, 0, "farm");
            new AssignDieCommand(0, 0, "farm").Execute(state);

            Assert.AreEqual(8, preview);
            Assert.AreEqual(preview, ProductionRules.Produced(state, ResourceType.Food));
        }
    }
}
