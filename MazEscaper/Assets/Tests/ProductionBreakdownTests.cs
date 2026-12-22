using NUnit.Framework;
using Core;

namespace Tests
{
    // Rozbicie produkcji na bazę i premie (8 jednostek za punkt).
    public class ProductionBreakdownTests
    {
        private static GameState DayState()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            return state;
        }

        private static void Assign(GameState state, int residentId, string targetId, int points)
        {
            for (int i = 0; i < points; i++)
                TestHelpers.AddDie(state, residentId, targetId);
        }

        [Test]
        public void Breakdown_NoBonus_OnlyBase()
        {
            var state = DayState();
            Assign(state, 0, "farm", 3);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual(ResourceType.Food, b.Resource);
            Assert.AreEqual(24, b.Base);
            Assert.AreEqual(0, b.Bonus);
            Assert.AreEqual(24, b.Total);
        }

        [Test]
        public void Breakdown_TraitBonusOnlyOnItsResource()
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 0, "farmer");
            Assign(state, 0, "farm", 3);
            Assign(state, 0, "well", 0);

            var farm = ProductionRules.Breakdown(state, 0, "farm");

            // Kości 4 + Rolnik = 5 oczek: wysoki próg, 12 zamiast 8 na kość.
            Assert.AreEqual(24, farm.Base);
            Assert.AreEqual(12, farm.TraitBonus);
            Assert.AreEqual(0, farm.StatusBonus);
            Assert.AreEqual(36, farm.Total);
        }

        [Test]
        public void Breakdown_FarmerWithSkill_BonusesCountedInOrder()
        {
            var state = DayState();
            TestHelpers.SetDice(state, 3);
            TestHelpers.SetTrait(state, 0, "farmer");
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Skill), false, "farm");
            Assign(state, 0, "farm", 3);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            // 3 oczka: Rolnik +1 = 4 (ten sam próg, nic), Wprawa +1 = 5 (wysoki próg, +4 na kość).
            Assert.AreEqual(24, b.Base);
            Assert.AreEqual(0, b.TraitBonus);
            Assert.AreEqual(12, b.StatusBonus);
            Assert.AreEqual(36, b.Total);
        }

        // Części zawsze sumują się do całości; 4 + Rolnik + Wprawa = 6 oczek (wysoki próg).
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Breakdown_PartsSumToTotal_AndMatchProduced(int points)
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 0, "farmer");
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Skill), false, "farm");
            Assign(state, 0, "farm", points);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual(b.Total, b.Base + b.TraitBonus + b.StatusBonus);
            Assert.AreEqual(points * 8 * 150 / 100, b.Total);
            Assert.AreEqual(b.Total, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Breakdown_NoPointsOrUnknown_IsZero()
        {
            var state = DayState();

            Assert.AreEqual(0, ProductionRules.Breakdown(state, 0, "farm").Total);
            Assert.AreEqual(0, ProductionRules.Breakdown(state, 0, AssignmentPlan.RestId).Total);
            Assert.AreEqual(0, ProductionRules.Breakdown(state, 99, "farm").Total);
        }

        [Test]
        public void ProducedOn_SumsAllResidentsOnPosition()
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 1, "farmer");
            Assign(state, 0, "farm", 2);
            Assign(state, 1, "farm", 3);
            Assign(state, 2, "well", 3);

            Assert.AreEqual(16 + 36, ProductionRules.ProducedOn(state, "farm"));
            Assert.AreEqual(24, ProductionRules.ProducedOn(state, "well"));
        }
    }
}
