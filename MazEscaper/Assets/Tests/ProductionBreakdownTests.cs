using NUnit.Framework;
using Core;

namespace Tests
{
    // Oczka jednej osoby na stanowisku: wyrzucone, cecha i status osobno.
    public class ProductionBreakdownTests
    {
        private static GameState DayState()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            return state;
        }

        private static void Assign(GameState state, int residentId, string targetId, int dice)
        {
            for (int i = 0; i < dice; i++)
                TestHelpers.AddDie(state, residentId, targetId);
        }

        [Test]
        public void Breakdown_NoBonus_OnlyBase()
        {
            var state = DayState();
            Assign(state, 0, "farm", 3);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual(ResourceType.Food, b.Resource);
            Assert.AreEqual((12, 0, 0, 12), (b.Base, b.TraitBonus, b.StatusBonus, b.Total));
        }

        [Test]
        public void Breakdown_FarmerWithSkill_PartsSeparate()
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 0, "farmer", "tracker");
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Skill), false, "farm");
            Assign(state, 0, "farm", 3);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual((12, 3, 3, 18), (b.Base, b.TraitBonus, b.StatusBonus, b.Total));
        }

        // Premia działa też na szóstce, a części sumują się do całości.
        [Test]
        public void Breakdown_BonusRaisesSixAboveFaces()
        {
            var state = DayState();
            TestHelpers.SetTrait(state, 0, "farmer");
            state.Dice.Set(0, new[] { 6, 5 });
            Assign(state, 0, "farm", 2);

            var b = ProductionRules.Breakdown(state, 0, "farm");

            Assert.AreEqual((11, 2, 0, 13), (b.Base, b.TraitBonus, b.StatusBonus, b.Total));
        }

        [Test]
        public void Breakdown_NoDiceOrUnknown_IsZero()
        {
            var state = DayState();

            Assert.AreEqual(0, ProductionRules.Breakdown(state, 0, "farm").Total);
            Assert.AreEqual(0, ProductionRules.Breakdown(state, 0, AssignmentPlan.RestId).Total);
            Assert.AreEqual(0, ProductionRules.Breakdown(state, 99, "farm").Total);
        }
    }
}
