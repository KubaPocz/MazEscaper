using NUnit.Framework;
using UnityEngine;
using World;

namespace Tests
{
    public class LabelPlacementTests
    {
        private static readonly Rect Panel = new Rect(0, 0, 400, 500);

        [Test]
        public void NoOverlap_DoesNotMove()
        {
            Assert.AreEqual(Vector2.zero, LabelPlacement.PushOut(new Rect(420, 100, 100, 50), new Vector2(470, 100), new[] { Panel }, 8));
        }

        [Test]
        public void PartlyCovered_MovesShortestWay()
        {
            Assert.AreEqual(new Vector2(58, 0), LabelPlacement.PushOut(new Rect(350, 100, 200, 50), new Vector2(450, 100), new[] { Panel }, 8));
            Assert.AreEqual(new Vector2(0, 28), LabelPlacement.PushOut(new Rect(100, 480, 200, 50), new Vector2(200, 505), new[] { Panel }, 8));
        }

        [Test]
        public void BuildingUnderPanel_KeepsLabel()
        {
            Assert.AreEqual(Vector2.zero, LabelPlacement.PushOut(new Rect(300, 100, 200, 50), new Vector2(390, 100), new[] { Panel }, 8));
        }

        // Wieża pod górnym paskiem, gdy lista osadników rozszerzyła się pod Shiftem: ani w górę, ani w dół, tylko w bok.
        [Test]
        public void TwoPanels_LeavesBoth()
        {
            var side = new Rect(0, 0, 400, 500);
            var top = new Rect(0, 510, 1000, 90);
            var label = new Rect(350, 470, 100, 50);
            Vector2 push = LabelPlacement.PushOut(label, new Vector2(420, 470), new[] { top, side }, 8);
            Assert.AreEqual(new Vector2(58, -18), push);
        }
    }
}
