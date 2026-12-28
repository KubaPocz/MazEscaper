using Core;
using NUnit.Framework;
using UnityEngine;
using World;

namespace Tests
{
    // Postacie w osadzie: gdzie idą, jak chodzą, kto zajmuje który punkt i jak przebiega marsz.
    public class SettlerFigureTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            TestHelpers.SetDice(state, 4);
            return state;
        }

        private static string PlaceOfFirst(GameState state)
        {
            return SettlerActivity.PlaceOf(state, state.Residents[0]);
        }

        private static SettlerGait GaitWith(params string[] statusIds)
        {
            GameState state = DayState();
            Resident resident = state.Residents[0];
            foreach (string id in statusIds)
                resident.Statuses.Add(new ResidentStatus(state.Content.FindStatus(id), null));
            return SettlerActivity.GaitOf(resident);
        }

        // ---------- gdzie ----------

        [Test]
        public void WithoutDice_StaysInCamp()
        {
            Assert.AreEqual(SettlerActivity.CampId, PlaceOfFirst(DayState()));
        }

        [Test]
        public void MostDiceDecide_FirstPlaceWinsTie()
        {
            GameState state = DayState();
            int id = state.Residents[0].Id;
            state.Assignments.Add(id, 0, "well");
            state.Assignments.Add(id, 1, "farm");
            Assert.AreEqual("well", PlaceOfFirst(state));
            state.Assignments.Add(id, 2, "farm");
            Assert.AreEqual("farm", PlaceOfFirst(state));
        }

        [Test]
        public void OtherPeoplesDice_DoNotCount()
        {
            GameState state = DayState();
            state.Assignments.Add(state.Residents[1].Id, 0, "farm");
            Assert.AreEqual(SettlerActivity.CampId, PlaceOfFirst(state));
        }

        [Test]
        public void Evening_EveryoneComesToCamp()
        {
            GameState state = DayState();
            state.Assignments.Add(state.Residents[0].Id, 0, "farm");
            state.Phase = Phase.Evening;
            Assert.AreEqual(SettlerActivity.CampId, PlaceOfFirst(state));
        }

        [Test]
        public void Expedition_WaitsBehindGate_OthersStay()
        {
            GameState state = DayState();
            var plan = new ExpeditionPlan(MissionType.Mapping, 0, new[] { state.Residents[0].Id, state.Residents[1].Id });
            var estimate = new ExpeditionEstimate(ExpeditionBlockReason.None, days: 1, departureDay: state.CurrentDay);
            var expedition = new Expedition(1, plan, estimate, new EquipmentItem[0]);
            state.Expeditions.Add(expedition);
            Assert.AreEqual(SettlerActivity.GateId, PlaceOfFirst(state));
            Assert.AreEqual(SettlerActivity.CampId, SettlerActivity.PlaceOf(state, state.Residents[2]));
        }

        // ---------- jak ----------

        [Test]
        public void Gait_ShowsWorstState()
        {
            Assert.AreEqual(SettlerGait.WalkNormal, GaitWith());
            Assert.AreEqual(SettlerGait.WalkLight, GaitWith(StatusIds.Rested));
            Assert.AreEqual(SettlerGait.WalkTired, GaitWith(StatusIds.Rested, StatusIds.Fatigue));
            Assert.AreEqual(SettlerGait.WalkHurt, GaitWith(StatusIds.Fatigue, StatusIds.Wounded));
        }

        // ---------- punkty ----------

        [Test]
        public void Spots_KeepOwn_TakeFree_ShareWhenFull()
        {
            var allocation = new SpotAllocation();
            var farm = new[] { 3, 4 };
            Assert.AreEqual(3, allocation.Take(1, farm));
            Assert.AreEqual(4, allocation.Take(2, farm));
            Assert.AreEqual(3, allocation.Take(1, farm));
            Assert.AreEqual(3, allocation.Take(5, farm));
            Assert.AreEqual(-1, allocation.Take(6, new int[0]));
        }

        [Test]
        public void Spots_LeavingFreesPlace()
        {
            var allocation = new SpotAllocation();
            allocation.Take(1, new[] { 3, 4 });
            allocation.Take(1, new[] { 7 });
            Assert.AreEqual(3, allocation.Take(2, new[] { 3, 4 }));
            allocation.Release(1);
            Assert.AreEqual(7, allocation.Take(8, new[] { 7, 9 }));
        }

        // ---------- marsz ----------

        [Test]
        public void Route_GoesRoundCorner_AndStopsAtEnd()
        {
            var route = new WalkRoute(new[] { Vector3.zero, new Vector3(2, 0, 0), new Vector3(2, 0, 3) });
            route.Advance(3);
            Assert.AreEqual(new Vector3(2, 0, 1), route.Position);
            Assert.AreEqual(Vector3.forward, route.Direction);
            Assert.IsFalse(route.Arrived);
            route.Advance(100);
            Assert.AreEqual(new Vector3(2, 0, 3), route.Position);
            Assert.IsTrue(route.Arrived);
        }

        [Test]
        public void Route_SkipsRepeatedPoints()
        {
            var route = new WalkRoute(new[] { Vector3.one, Vector3.one, Vector3.one });
            route.Advance(0.1f);
            Assert.IsTrue(route.Arrived);
            Assert.AreEqual(Vector3.one, route.Position);
        }
    }
}
