using Core;
using NUnit.Framework;

namespace Tests
{
    // Gotowość fazy (Etap 0 prototypu 2.0): przycisk fazy świeci się, gdy nic zalecanego nie zostało.
    public class PhaseReadinessTests
    {
        private static GameState State(Phase phase)
        {
            GameState state = TestHelpers.MakeState(content: TestHelpers.WoundContent(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = phase;
            return state;
        }

        private static void SpendAllPoints(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                foreach (string target in AssignmentRules.TargetsToday(state))
                {
                    while (AssignmentRules.CanAssign(state, resident.Id, target))
                        new AssignPointCommand(resident.Id, target).Execute(state);
                }
            }
        }

        [Test]
        public void Day_UnspentPoints_UntilEverythingAssigned()
        {
            GameState state = State(Phase.Day);
            CollectionAssert.AreEqual(new[] { PhaseTodo.UnspentPoints }, PhaseReadiness.Pending(state));
            Assert.AreEqual(5, PhaseReadiness.ResidentsWithUnspentPoints(state).Count);

            SpendAllPoints(state);

            Assert.IsTrue(PhaseReadiness.IsReady(state));
        }

        [Test]
        public void Day_PointThatCannotGoAnywhere_IsNotUnspent()
        {
            GameState state = State(Phase.Day);
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus(StatusIds.Exhaustion), false);
            SpendAllPoints(state);

            Assert.Greater(AssignmentRules.FreePoints(state, state.Residents[0].Id), 0, "Silne zmeczenie: odpoczynek 1, reszta zostaje");
            Assert.IsTrue(PhaseReadiness.IsReady(state));
        }

        [Test]
        public void Evening_ExpeditionPossible_UntilPlanned()
        {
            GameState state = State(Phase.Evening);
            CollectionAssert.AreEqual(new[] { PhaseTodo.ExpeditionNotPlanned }, PhaseReadiness.Pending(state));

            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, new GridPosition(2, 1), new[] { 0, 1 })).Execute(state);

            Assert.IsTrue(PhaseReadiness.IsReady(state));
        }

        [Test]
        public void Evening_NobodyCanGo_NothingToDo()
        {
            GameState state = State(Phase.Evening);
            for (int i = 1; i < state.Residents.Count; i++)
                StatusSystem.Grant(state, state.Residents[i], state.Content.FindStatus(StatusIds.Wounded), false);

            Assert.IsFalse(PhaseReadiness.CanPlanAnyExpedition(state), "zostala jedna zdrowa osoba");
            Assert.IsTrue(PhaseReadiness.IsReady(state));
        }

        [Test]
        public void Morning_AlwaysReady()
        {
            Assert.IsTrue(PhaseReadiness.IsReady(State(Phase.Morning)));
        }
    }
}
