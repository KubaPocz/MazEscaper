using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Lista osadników: treść wiersza, zdjęcia i szczegóły pod klawiszem.
    public class SettlerListTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            TestHelpers.SetDice(state, 4);
            return state;
        }

        private static SettlerRow Row(GameState state, int index = 0)
        {
            return SettlerRowBuilder.Build(state)[index];
        }

        private static void Give(GameState state, Resident resident, string statusId)
        {
            StatusDefinition definition = state.Content.FindStatus(statusId);
            resident.Statuses.Add(new ResidentStatus(definition, definition.DurationDays));
        }

        // ---------- kości ----------

        [Test]
        public void FreeDice_ShowValues()
        {
            SettlerRow row = Row(DayState());
            Assert.AreEqual(3, row.Dice.Count);
            Assert.IsTrue(row.Dice.All(die => !die.IsPlaced && die.Value == 4 && !die.Wasted));
        }

        [Test]
        public void PlacedDie_LeavesIconOfItsPlace_AndCanBeTakenBack()
        {
            GameState state = DayState();
            new AssignDieCommand(state.Residents[0].Id, 1, "farm").Execute(state);
            SettlerRow row = Row(state);
            Assert.AreEqual("farm", row.Dice[1].PlaceIconId);
            Assert.AreEqual("Uprawa", row.Dice[1].PlaceName);
            Assert.IsTrue(row.Dice[1].CanTakeBack);
            Assert.IsFalse(row.Dice[0].IsPlaced);
        }

        [Test]
        public void DayOff_WastesOtherDice()
        {
            GameState state = DayState();
            new AssignDieCommand(state.Residents[0].Id, 0, AssignmentPlan.RestId).Execute(state);
            SettlerRow row = Row(state);
            Assert.AreEqual(AssignmentPlan.RestId, row.Dice[0].PlaceIconId);
            Assert.IsTrue(row.Dice[1].Wasted && row.Dice[2].Wasted);
        }

        [Test]
        public void Reroll_IsShownOnlyWhenSomeoneHasIt()
        {
            GameState state = DayState();
            Assert.AreEqual(0, Row(state).Rerolls);
            Assert.IsFalse(Row(state).Dice[0].CanReroll);
            TestHelpers.SetDice(state, 4, rerolls: 1);
            Assert.AreEqual(1, Row(state).Rerolls);
            Assert.IsTrue(Row(state).Dice[0].CanReroll);
        }

        // ---------- racja i wyprawa ----------

        [Test]
        public void Ration_AppearsOnlyInShortage()
        {
            GameState state = DayState();
            Assert.IsNull(Row(state).Ration);
            state.Storehouse.Food.RemoveResource(state.Storehouse.Food.CurrentAmount - 4);
            SettlerRation ration = Row(state).Ration;
            Assert.IsNotNull(ration);
            Assert.AreEqual(state.Residents[0].RationReserved, ration.Reserved);
        }

        [Test]
        public void PersonOnExpedition_ShowsZoneInsteadOfDice()
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            const int target = TestHelpers.Near;
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, target, new[] { state.Residents[0].Id, state.Residents[1].Id })).Execute(state);
            PhaseSystem.NextPhase(state);
            SettlerRow row = Row(state);
            Assert.IsTrue(row.IsAway);
            StringAssert.Contains(state.Labyrinth.LabelOf(target), row.AwayZone);
            Assert.IsEmpty(row.Dice);
            StringAssert.Contains("Wraca:", row.Details);
            Assert.IsFalse(Row(state, 2).IsAway);
        }

        // ---------- statusy i szczegóły ----------

        [Test]
        public void Statuses_AreIconsOnly_NamesAreInDetails()
        {
            GameState state = DayState();
            Give(state, state.Residents[0], "sickness");
            SettlerRow row = Row(state);
            StringAssert.Contains("name=\"sickness\"", row.Statuses);
            StringAssert.DoesNotContain("Choroba", row.Statuses);
            StringAssert.Contains("Choroba 3d", row.Details);
            StringAssert.Contains("-1 oczko", row.Details);
        }

        [Test]
        public void Stress_HasBarWithThresholds_AndItsEffectInDetails()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 60;
            SettlerRow row = Row(state);
            Assert.AreEqual(0.6f, row.Stress, 0.001f);
            CollectionAssert.AreEqual(new[] { state.Config.StressPipPenaltyMin / 100f, state.Config.StressFearMin / 100f }, row.StressMarks);
            StringAssert.Contains("-1 oczko", row.Details);
            state.Residents[0].Stress = 85;
            StringAssert.Contains("Strach", Row(state).Details);
        }

        [Test]
        public void EveryTarget_HasIcon()
        {
            GameContent content = GameContent.CreatePrototype();
            var targets = new List<string> { AssignmentPlan.RestId };
            targets.AddRange(content.Positions.Select(position => position.Id));
            targets.AddRange(content.Actions.Select(action => action.Id));
            foreach (string target in targets)
                Assert.IsNotNull(UiItemIcons.Get(UiTargets.IconId(content, target)), target);
        }

        [Test]
        public void DetailsMode_TellsListenersOnlyAboutChanges()
        {
            var heard = new List<bool>();
            void Listen(bool shown) => heard.Add(shown);
            DetailsMode.Set(false);
            DetailsMode.Changed += Listen;
            try
            {
                DetailsMode.Set(true);
                DetailsMode.Set(true);
                DetailsMode.Set(false);
            }
            finally
            {
                DetailsMode.Changed -= Listen;
            }
            CollectionAssert.AreEqual(new[] { true, false }, heard);
        }

        // ---------- zdjęcia ----------

        [Test]
        public void EveryName_HasFittingLook_AndEveryLookHasPhoto()
        {
            var names = new HashSet<string>();
            for (int seed = 1; seed <= 60; seed++)
                foreach (Resident resident in new GameState(new GameConfig(), new SeededRandom(seed), GameContent.CreatePrototype()).Residents)
                    names.Add(resident.Name);
            foreach (string name in names)
                Assert.IsTrue(UiPortraits.Looks.Any(look => look.Fits(name)), name);
            Assert.IsTrue(UiPortraits.Looks.All(look => look.Photo != null));
        }

        [Test]
        public void Looks_DoNotRepeat_WhileThereIsEnough()
        {
            var looks = new[] { new SettlerLook("a", null, "Ola", "Ewa"), new SettlerLook("b", null, "Ola", "Ewa"), new SettlerLook("c", null, "Jan") };
            List<SettlerLook> assigned = SettlerLooks.Assign(new[] { "Ola", "Ewa", "Jan" }, looks);
            Assert.AreEqual(3, assigned.Distinct().Count());
            Assert.AreEqual("c", assigned[2].Id);
        }

        [Test]
        public void RepeatedFace_IsMirrored()
        {
            GameState state = DayState();
            state.Residents.Clear();
            string[] names = { "Marek", "Piotr", "Tomek", "Janek" };
            for (int i = 0; i < names.Length; i++)
                state.Residents.Add(new Resident(i, names[i]));
            Assert.AreEqual(3, names.Select((_, i) => UiPortraits.Of(state, i).Photo).Distinct().Count());
            CollectionAssert.AreEqual(new[] { false, false, false, true }, names.Select((_, i) => UiPortraits.Of(state, i).Mirrored));
        }

        [Test]
        public void Portraits_StayTheSame_AfterSomeoneDies()
        {
            GameState state = DayState();
            Dictionary<int, Sprite> before = state.Residents.ToDictionary(resident => resident.Id, resident => UiPortraits.Of(state, resident.Id).Photo);
            Resident lost = state.Residents[0];
            state.Residents.Remove(lost);
            state.Fallen.Add(new FallenResident(lost.Id, lost.Name, state.CurrentDay, "rana"));
            foreach (KeyValuePair<int, Sprite> person in before)
                Assert.AreSame(person.Value, UiPortraits.Of(state, person.Key).Photo);
        }
    }
}
