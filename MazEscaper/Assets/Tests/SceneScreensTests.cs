using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;
using World;

namespace Tests
{
    // Ekran nowej gry i zakończenia na tle osady: ujęcia, mur za bramą, miejsca postaci i tabliczki.
    public class SceneScreensTests
    {
        private static GameState State()
        {
            return TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
        }

        // ---------- interfejs i postacie ----------

        [Test]
        public void GameplayUi_HiddenBeforeStartAndAfterEnd()
        {
            GameState state = State();
            state.StartingKits.Clear();
            Assert.IsTrue(GameplayUi.IsShown(state));
            state.StartingKits.Add("rope");
            Assert.IsFalse(GameplayUi.IsShown(state));
            state.StartingKits.Clear();
            state.Outcome = GameOutcome.LabyrinthClosed;
            Assert.IsFalse(GameplayUi.IsShown(state));
        }

        [TestCase(GameOutcome.Escaped, SettlerActivity.EscapeId)]
        [TestCase(GameOutcome.LabyrinthClosed, SettlerActivity.CampId)]
        public void AfterGame_EveryoneLeavesWork(GameOutcome outcome, string expected)
        {
            GameState state = State();
            state.Phase = Phase.Day;
            TestHelpers.SetDice(state, 4);
            Resident resident = state.Residents[0];
            state.Assignments.Add(resident.Id, 0, "farm");
            state.Outcome = outcome;
            Assert.AreEqual(expected, SettlerActivity.PlaceOf(state, resident));
        }

        // ---------- ujęcia ----------

        [Test]
        public void Shot_LerpKeepsEndsAndScalesEvenly()
        {
            var near = new CameraShot(Vector2.zero, 6);
            var far = new CameraShot(new Vector2(10, 0), 24, 90);
            Assert.AreEqual(6, CameraShot.Lerp(near, far, 0).Size, 0.001f);
            Assert.AreEqual(24, CameraShot.Lerp(near, far, 1).Size, 0.001f);
            Assert.AreEqual(12, CameraShot.Lerp(near, far, 0.5f).Size, 0.001f);
            Assert.AreEqual(45, CameraShot.Lerp(near, far, 0.5f).Turn, 0.001f);
        }

        // Zwykła kamera widzi za osadą boki 0 i 270; obrócona do bramy ma ją zawsze za osadą.
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Wall_WithGateStandsBehindSettlement(int side)
        {
            const float yaw = 135;
            Assert.AreEqual(side == 0 || side == 3, SettlementWallLayout.IsBehind(side, yaw));
            Assert.IsTrue(SettlementWallLayout.IsBehind(side, yaw + side * 90));
            Assert.AreEqual(2, Enumerable.Range(0, SettlementWallLayout.Sides).Count(i => SettlementWallLayout.IsBehind(i, yaw + side * 90)));
        }

        [Test]
        public void EscapeGate_PointInside_IsTowardsSettlement()
        {
            var holder = new GameObject("test");
            try
            {
                var gate = holder.AddComponent<EscapeGate>();
                gate.PlaceAt(new SettlementWallPiece(SettlementWallKind.Gate, 90, 10, SettlementWallLayout.GateWidth), 64);
                Assert.AreEqual(90, gate.Turn);
                float distance = holder.transform.position.magnitude;
                Assert.Less(gate.PointInside(new Vector2(0, 20)).magnitude, distance);
                Assert.Less((holder.transform.position + gate.WalkStart).magnitude, distance);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        // ---------- tabliczki osób ----------

        [Test]
        public void Tags_SplitByMiddle_NoSideOverloaded()
        {
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, TagColumn.LeftOf(new[] { 10f, 90f, 40f, 70f }, 50));
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, TagColumn.LeftOf(new[] { 1f, 2f, 3f, 4f, 5f }, 50));
            Assert.AreEqual(2, TagColumn.LeftOf(new[] { 61f, 62f, 63f, 64f, 65f }, 50).Count);
        }

        [Test]
        public void Tags_StayAtHeads_WhenThereIsRoom()
        {
            CollectionAssert.AreEqual(new[] { 300f, 100f }, TagColumn.Place(new[] { 300f, 100f }, new[] { 50f, 50f }, 10, 0, 400));
        }

        [Test]
        public void Tags_NeverOverlapAndStayAboveBottom()
        {
            var heights = new[] { 80f, 60f, 80f };
            List<float> centers = TagColumn.Place(new[] { 60f, 55f, 20f }, heights, 10, 0, 400);
            Assert.GreaterOrEqual(centers[2] - heights[2] / 2, 0);
            for (int i = 1; i < centers.Count; i++)
                Assert.GreaterOrEqual(centers[i - 1] - heights[i - 1] / 2 + 0.01f, centers[i] + heights[i] / 2 + 10);
        }
    }
}
