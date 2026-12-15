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
                state.Assignments.Add(residentId, targetId);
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

            Assert.AreEqual(24, farm.Base);
            Assert.AreEqual(6, farm.TraitBonus);
            Assert.AreEqual(0, farm.StatusBonus);
            Assert.AreEqual(30, farm.Total);
        }

        [Test]
        public void Breakdown_FarmerWithSkill_BothBonusesFromBase()
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 0, "farmer");
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Skill), false, "farm");
            Assign(state, 0, "farm", 3);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual(24, b.Base);
            Assert.AreEqual(6, b.TraitBonus);
            Assert.AreEqual(6, b.StatusBonus);
            Assert.AreEqual(36, b.Total);
        }

        // Zaokrąglenie w dół łącznej premii; części zawsze sumują się do całości.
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

            Assert.AreEqual(16 + 30, ProductionRules.ProducedOn(state, "farm"));
            Assert.AreEqual(24, ProductionRules.ProducedOn(state, "well"));
        }
    }
}
