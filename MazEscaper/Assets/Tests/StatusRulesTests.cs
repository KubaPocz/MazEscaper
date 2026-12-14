using NUnit.Framework;
using Core;

namespace Tests
{
    public class StatusRulesTests
    {
        private static StatusDefinition Negative(string id, int apPenalty = 1, string[] blocked = null) =>
            new StatusDefinition(id, id, true, apPenalty, 2, true, blocked);

        private static StatusDefinition Positive(string id) =>
            new StatusDefinition(id, id, false, 0, 1);

        // Dodaje status z pominięciem reguł (do sprawdzania samych obliczeń).
        private static void Put(Resident resident, StatusDefinition definition)
        {
            resident.Statuses.Add(new ResidentStatus(definition, definition.DurationDays));
        }

        [Test]
        public void AvailablePoints_NoStatuses_IsBase()
        {
            var state = TestHelpers.MakeState();

            Assert.AreEqual(3, StatusRules.AvailablePoints(state.Config, state.Residents[0]));
        }

        // Kary sumują się, ale łącznie najwyżej -2 (GDD 5.8).
        [TestCase(new[] { 1 }, 2)]
        [TestCase(new[] { 1, 1 }, 1)]
        [TestCase(new[] { 2, 1 }, 1)]
        [TestCase(new[] { 1, 1, 1 }, 1)]
        [TestCase(new[] { 0 }, 3)]
        public void AvailablePoints_PenaltiesAreCapped(int[] penalties, int expected)
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            for (int i = 0; i < penalties.Length; i++)
                Put(resident, Negative("s" + i, penalties[i]));

            Assert.AreEqual(expected, StatusRules.AvailablePoints(state.Config, resident));
        }

        // Nawet gdy limit kary pozwala zejść niżej, osoba zdolna do pracy ma co najmniej 1 PA.
        [Test]
        public void AvailablePoints_NeverBelowMinimum()
        {
            var state = TestHelpers.MakeState();
            state.Config.MaxTotalApPenalty = 5;
            var resident = state.Residents[0];
            Put(resident, Negative("a", 2));
            Put(resident, Negative("b", 2));

            Assert.AreEqual(4, StatusRules.ApPenalty(state.Config, resident));
            Assert.AreEqual(1, StatusRules.AvailablePoints(state.Config, resident));
        }

        [Test]
        public void CanReceive_SameNegativeTwice_IsFalse()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            var cold = Negative("cold");
            Put(resident, cold);

            Assert.IsFalse(StatusRules.CanReceive(state, resident, cold, false));
        }

        [Test]
        public void CanReceive_NegativeLimit_ThirdNegativeRejected()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            Put(resident, Negative("a"));

            Assert.IsTrue(StatusRules.CanReceive(state, resident, Negative("b"), false));
            Put(resident, Negative("b"));
            Assert.IsFalse(StatusRules.CanReceive(state, resident, Negative("c"), false));
        }

        [Test]
        public void CanReceive_Positive_AllowedAtNegativeLimitAndWhenAlreadyPresent()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            var rested = Positive("rested");
            Put(resident, Negative("a"));
            Put(resident, Negative("b"));
            Put(resident, rested);

            Assert.IsTrue(StatusRules.CanReceive(state, resident, rested, true));
        }

        [Test]
        public void CanReceive_Protected_BlocksOnlyNegativeFromActivity()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            resident.ProtectedUntilDay = state.CurrentDay;

            Assert.IsFalse(StatusRules.CanReceive(state, resident, Negative("burn"), true));
            Assert.IsTrue(StatusRules.CanReceive(state, resident, Negative("cold"), false));
            Assert.IsTrue(StatusRules.CanReceive(state, resident, Positive("rested"), true));
        }

        [TestCase(1, 1, true)]
        [TestCase(1, 2, true)]
        [TestCase(2, 1, false)]
        [TestCase(1, 0, false)]
        public void IsProtected_UntilDayInclusive(int currentDay, int protectedUntil, bool expected)
        {
            var state = TestHelpers.MakeState();
            state.CurrentDay = currentDay;
            state.Residents[0].ProtectedUntilDay = protectedUntil;

            Assert.AreEqual(expected, StatusRules.IsProtected(state, state.Residents[0]));
        }

        [Test]
        public void IsBlocked_OnlyListedPositions()
        {
            var state = TestHelpers.MakeState();
            var resident = state.Residents[0];
            Put(resident, Negative("burn", 0, new[] { "farm" }));

            Assert.IsTrue(StatusRules.IsBlocked(resident, "farm"));
            Assert.IsFalse(StatusRules.IsBlocked(resident, "well"));
            Assert.IsFalse(StatusRules.IsBlocked(resident, AssignmentPlan.RestId));
        }
    }
}
