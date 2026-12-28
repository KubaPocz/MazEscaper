using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Kości osadników (prototyp 2.0, Etap 2): rzut poranny, kary statusów, wymagania celów, podpowiadana kość, zapis.
    public class DiceTests
    {
        private const int Near = TestHelpers.Near;

        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(content: TestHelpers.WoundContent());
            state.Phase = Phase.Day;
            return state;
        }

        private static void Grant(GameState state, int residentId, string statusId)
        {
            StatusSystem.Grant(state, state.Residents[residentId], state.Content.FindStatus(statusId), false);
        }

        [Test]
        public void MorningRoll_EveryResidentThreeDiceInRange()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(7));
            DiceSystem.RollMorning(state);

            foreach (Resident resident in state.Residents)
            {
                ResidentDice dice = state.Dice.Of(resident.Id);
                Assert.AreEqual(3, dice.Count, resident.Name);
                Assert.IsTrue(dice.Values.All(v => v >= 1 && v <= 6), resident.Name);
                Assert.AreEqual(0, dice.RerollsLeft);
            }
        }

        [Test]
        public void MorningRoll_StatusPenalties_CappedAndNeverBelowOneDie()
        {
            GameState state = TestHelpers.MakeState(content: TestHelpers.WoundContent());
            Grant(state, 0, StatusIds.Fatigue);
            Grant(state, 1, StatusIds.SevereWound);
            Grant(state, 1, StatusIds.Hunger);
            DiceSystem.RollMorning(state);

            Assert.AreEqual(2, state.Dice.Count(0), "Zmeczenie: -1 kosc");
            Assert.AreEqual(1, state.Dice.Count(1), "kara 3 przycieta do 2, zostaje 1 kosc");
            Assert.AreEqual(3, state.Dice.Count(2));
        }

        // Zgłoszenie z ankiety: "czasami przerzucaly sie wszystkie kostki". Przerzut zmienia tylko wskazaną kość.
        [Test]
        public void Reroll_ChangesOnlyChosenDie()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                GameState state = TestHelpers.MakeState(random: new SeededRandom(seed));
                state.Phase = Phase.Day;
                foreach (Resident resident in state.Residents)
                    state.Dice.Set(resident.Id, new[] { 2, 4, 6 }, rerolls: 1);
                int chosen = seed % 3;
                new RerollDieCommand(0, chosen).Execute(state);
                foreach (Resident resident in state.Residents)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (resident.Id != 0 || i != chosen)
                            Assert.AreEqual(2 + 2 * i, state.Dice.Value(resident.Id, i), $"seed {seed}, osoba {resident.Id}, kosc {i}");
                    }
                }
                Assert.AreEqual(0, state.Dice.Of(0).RerollsLeft);
            }
        }

        [Test]
        public void MorningRoll_RestedGetsReroll()
        {
            GameState state = TestHelpers.MakeState();
            Grant(state, 0, StatusIds.Rested);
            DiceSystem.RollMorning(state);

            Assert.AreEqual(1, state.Dice.Of(0).RerollsLeft);
            Assert.AreEqual(0, state.Dice.Of(1).RerollsLeft);
        }

        [Test]
        public void MorningRoll_CrewInLabyrinthDoesNotRoll()
        {
            GameState state = TestHelpers.MakeState(content: TestHelpers.NoEventsContent(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 })).Execute(state);

            PhaseSystem.NextPhase(state); // nowy dzień: wymarsz i rzut

            Assert.AreEqual(0, state.Dice.Count(0));
            Assert.AreEqual(0, state.Dice.Count(1));
            Assert.AreEqual(3, state.Dice.Count(2));
            Assert.AreEqual(0, DiceRules.Count(state, 0));
        }

        [Test]
        public void NewDay_NewRoll_PlanCleared()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom { NextIntReturnsMax = true });
            state.Phase = Phase.Day;
            TestHelpers.Assign(state, 0, "farm");

            PhaseSystem.NextPhase(state); // Wieczór
            PhaseSystem.NextPhase(state); // nowy dzień

            Assert.AreEqual(0, state.Assignments.Entries.Count);
            CollectionAssert.AreEqual(new[] { 6, 6, 6 }, state.Dice.Of(0).Values);
        }

        [TestCase(3, AssignBlockReason.DieTooLow)]
        [TestCase(4, AssignBlockReason.None)]
        [TestCase(6, AssignBlockReason.None)]
        public void Care_NeedsDieFourOrMore(int value, AssignBlockReason expected)
        {
            GameState state = DayState();
            Grant(state, 1, StatusIds.Wounded);
            state.Dice.Set(0, new[] { value });

            Assert.AreEqual(expected, AssignmentRules.BlockReason(state, 0, 0, "care"));
        }

        [Test]
        public void Care_SicknessPipPenaltyCountsForRequirement()
        {
            GameState state = DayState();
            Grant(state, 1, StatusIds.Wounded);
            Grant(state, 0, "sickness");
            state.Dice.Set(0, new[] { 4, 5 });

            Assert.AreEqual(AssignBlockReason.DieTooLow, AssignmentRules.BlockReason(state, 0, 0, "care"), "4 - 1 = 3");
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReason(state, 0, 1, "care"), "5 - 1 = 4");
        }

        [Test]
        public void BlockReasonAny_AllFreeDiceTooLow_IsDieTooLow()
        {
            GameState state = DayState();
            Grant(state, 1, StatusIds.Wounded);
            state.Dice.Set(0, new[] { 1, 3, 6 });
            new AssignDieCommand(0, 2, "farm").Execute(state);

            Assert.AreEqual(AssignBlockReason.DieTooLow, AssignmentRules.BlockReasonAny(state, 0, "care"));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "well"));
        }

        [Test]
        public void SuggestedDie_HighestForProduction_LowestSufficientForActionsAndRest()
        {
            GameState state = DayState();
            Grant(state, 1, StatusIds.Wounded);
            state.Dice.Set(0, new[] { 5, 2, 4 });
            Resident resident = state.Residents[0];

            Assert.AreEqual(0, DiceRules.SuggestedDie(state, resident, "farm"), "najwyzsza: 5");
            Assert.AreEqual(2, DiceRules.SuggestedDie(state, resident, "care"), "najnizsza 4+: 4");
            Assert.AreEqual(1, DiceRules.SuggestedDie(state, resident, AssignmentPlan.RestId), "najnizsza: 2");
        }

        [Test]
        public void SuggestedDie_SkipsAssignedDice()
        {
            GameState state = DayState();
            state.Dice.Set(0, new[] { 5, 2, 4 });
            new AssignDieCommand(0, 0, "well").Execute(state);

            Assert.AreEqual(2, DiceRules.SuggestedDie(state, state.Residents[0], "farm"));
        }

        [Test]
        public void Dice_AndDieAssignments_SurviveSaveAndLoad()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3));
            state.Phase = Phase.Day;
            state.Dice.Set(0, new[] { 6, 1, 3 }, rerolls: 1);
            new AssignDieCommand(0, 2, "well").Execute(state);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            CollectionAssert.AreEqual(new[] { 6, 1, 3 }, loaded.Dice.Of(0).Values);
            Assert.AreEqual(1, loaded.Dice.Of(0).RerollsLeft);
            Assert.AreEqual("well", loaded.Assignments.TargetOf(0, 2));
            Assert.IsNull(loaded.Assignments.TargetOf(0, 0));
            Assert.AreEqual(state.Dice.Count(1), loaded.Dice.Count(1));
        }

        [Test]
        public void SaveVersionOne_IsRejected()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3));
            SaveData data = SaveMapper.ToData(state);
            data.Version = 1;

            Assert.Throws<SaveFormatException>(() => SaveMapper.ToState(data, state.Content));
        }
    }
}
