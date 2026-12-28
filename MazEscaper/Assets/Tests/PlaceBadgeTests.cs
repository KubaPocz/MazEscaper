using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Tabliczki nad budynkami i wydarzenia: co widać, gdzie leżą kości i co zapowiada trzymana kość.
    public class PlaceBadgeTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            return state;
        }

        private static PlaceBadge Badge(GameState state, string placeId)
        {
            return PlaceBadges.Buildings(state).Find(badge => badge.PlaceId == placeId);
        }

        [Test]
        public void Tower_InvitesToPlanOnlyInTheEvening()
        {
            GameState state = DayState();
            Assert.IsEmpty(Badge(state, "tower").ButtonLabel);
            state.Phase = Phase.Evening;
            Assert.AreEqual("Zaplanuj wyprawę", Badge(state, "tower").ButtonLabel);
        }

        [Test]
        public void Stations_OpenTheirWindow()
        {
            foreach (string id in new[] { "farm", "well", "lumber", "quarry", "rest" })
                Assert.AreEqual(PlaceAction.Building, Badge(DayState(), id).Action, id);
        }

        [Test]
        public void EveryPlaceHasIconAndTitle()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 40;
            foreach (PlaceBadge badge in PlaceBadges.Buildings(state))
            {
                Assert.IsNotNull(UiItemIcons.Get(badge.IconId), badge.PlaceId);
                Assert.IsNotEmpty(badge.Title, badge.PlaceId);
            }
        }

        [Test]
        public void EmptyStation_ShowsOnlyIcon()
        {
            PlaceBadge farm = Badge(DayState(), "farm");
            Assert.IsEmpty(farm.Value);
            Assert.IsNull(farm.Progress);
            Assert.IsEmpty(farm.Crew);
        }

        [Test]
        public void StationWithDie_ShowsYieldProgressAndWorker()
        {
            GameState state = DayState();
            TestHelpers.Assign(state, 1, "farm");
            PlaceBadge farm = Badge(state, "farm");
            StringAssert.Contains($"+{ProductionRules.Station(state, "farm").Total}", farm.Value);
            Assert.IsNotNull(farm.Progress);
            Assert.AreEqual(1, farm.Crew.Count);
            Assert.AreEqual(state.Residents[1].Id, farm.Crew[0].ResidentId);
            Assert.AreEqual(1, farm.Crew[0].Dice.Count);
        }

        [Test]
        public void EmptyDeposit_IsMarked()
        {
            GameState state = DayState();
            Assert.IsFalse(Badge(state, "quarry").Depleted);
            state.Deposits.Set("quarry", 0);
            Assert.IsTrue(Badge(state, "quarry").Depleted);
        }

        // Tabela zniknęła, więc każda położona kość musi być widoczna w osadzie albo przy wydarzeniu.
        [Test]
        public void EveryTarget_WithDie_IsShownOnce()
        {
            GameState state = DayState();
            state.Construction = new Construction("granary");
            foreach (string id in new[] { "rats", "poisoning", "drought" })
                state.SettlementEvents.Add(new SettlementEvent(state.Content.FindEvent(id), state.CurrentDay, 1));
            var targets = new List<string> { AssignmentPlan.RestId };
            foreach (PositionDefinition position in state.Content.Positions)
                targets.Add(position.Id);
            foreach (ActionDefinition action in state.Content.Actions)
                targets.Add(action.Id);
            foreach (string target in targets)
            {
                state.Assignments.Clear();
                state.Assignments.Add(state.Residents[0].Id, 0, target);
                List<PlaceBadge> all = PlaceBadges.Buildings(state);
                all.AddRange(PlaceBadges.Events(state));
                Assert.AreEqual(1, all.FindAll(badge => badge.TargetId == target && badge.Crew.Count == 1).Count, target);
            }
        }

        [Test]
        public void Plot_WithoutConstruction_OpensUpgrades()
        {
            GameState state = DayState();
            PlaceBadge plot = Badge(state, PlaceBadges.BuildId);
            Assert.IsNull(plot.TargetId);
            Assert.AreEqual(PlaceAction.Upgrades, plot.Action);
            state.Construction = new Construction("granary", 1);
            plot = Badge(state, PlaceBadges.BuildId);
            Assert.AreEqual(PlaceBadges.BuildId, plot.TargetId);
            StringAssert.Contains($"1/{state.Config.ConstructionDice}", plot.Value);
        }

        [Test]
        public void Events_ShowSlotOnlyWhenDieFits()
        {
            GameState state = DayState();
            state.SettlementEvents.Add(new SettlementEvent(state.Content.FindEvent("rats"), state.CurrentDay, 1));
            Assert.IsTrue(PlaceBadges.Events(state).Find(badge => badge.IconId == "rats").ShowsSlot);
            state.Phase = Phase.Evening;
            Assert.IsFalse(PlaceBadges.Events(state).Find(badge => badge.IconId == "rats").ShowsSlot);
        }

        // ---------- podgląd ----------

        [Test]
        public void Preview_MatchesYieldAfterDrop()
        {
            GameState state = DayState();
            TestHelpers.Assign(state, 0, "farm");
            Resident resident = state.Residents[1];
            int before = ProductionRules.Station(state, "farm").Total;
            DropPreview preview = DropPreview.Of(state, resident.Id, 0, "farm");
            Assert.IsTrue(preview.Allowed);
            StringAssert.Contains($"+{before}", preview.Value);
            Assert.AreEqual(before, ProductionRules.Station(state, "farm").Total, "podgląd nie zmienia stanu");
            state.Assignments.Add(resident.Id, 0, "farm");
            StringAssert.Contains($"+{ProductionRules.Station(state, "farm").Total}<", preview.Value);
        }

        // Kość przenoszona z innego miejsca liczy się tak samo jak wolna.
        [Test]
        public void Preview_OfPlacedDie_WorksForMove()
        {
            GameState state = DayState();
            int id = state.Residents[1].Id;
            string free = DropPreview.Of(state, id, 0, "well").Value;
            state.Assignments.Add(id, 0, "farm");
            Assert.AreEqual(free, DropPreview.Of(state, id, 0, "well").Value);
            Assert.IsNull(DropPreview.Of(state, id, 0, "farm"));
        }

        [Test]
        public void Preview_NotAllowed_SaysWhy()
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            DropPreview preview = DropPreview.Of(state, state.Residents[0].Id, 0, "farm");
            Assert.IsFalse(preview.Allowed);
            Assert.IsNotEmpty(preview.Value);
        }

        // ---------- wyprawa ----------

        [Test]
        public void Tower_ShowsCrewAndDecision()
        {
            GameState state = DayState();
            Assert.AreEqual(PlaceAction.Labyrinth, Badge(state, PlaceBadges.TowerId).Action);
            state.Phase = Phase.Evening;
            var crew = new[] { state.Residents[0].Id, state.Residents[1].Id };
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, TestHelpers.Near, crew)).Execute(state);
            PlaceBadge tower = Badge(state, PlaceBadges.TowerId);
            Assert.AreEqual(2, tower.Crew.Count);
            StringAssert.Contains(state.Labyrinth.LabelOf(TestHelpers.Near), tower.Value);
            Assert.IsNull(tower.Progress, "ekipa jeszcze nie wyszła");
        }
    }
}
