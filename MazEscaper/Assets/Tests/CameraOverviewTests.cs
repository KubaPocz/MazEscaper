using NUnit.Framework;
using UnityEngine;
using World;

namespace Tests
{
    // Oddalanie kamery od osady do całego labiryntu.
    public class CameraOverviewTests
    {
        private const float ScreenHeight = 1000;
        private static readonly CameraLimits Limits = new CameraLimits { MapHalfSide = 60, MinSize = 10, MaxSize = 40, ZoomStep = 0.9f };
        private static readonly CameraOverview Overview = new CameraOverview { Pitch = 60, Yaw = 90, Size = 400, MapRadius = 400, ZoomStep = 0.8f };

        private static CameraFraming Create(float size)
        {
            return new CameraFraming(Limits, 40, 135, Vector2.zero, size, Overview);
        }

        [Test]
        public void OverSettlement_AngleDoesNotChange()
        {
            foreach (float size in new[] { 10f, 25f, 40f })
            {
                CameraFraming framing = Create(size);
                Assert.AreEqual(0, framing.Distance, 0.001f);
                Assert.AreEqual(40, framing.Pitch, 0.001f);
                Assert.AreEqual(135, framing.Yaw, 0.001f);
            }
        }

        [Test]
        public void ZoomingOut_EndsAboveWholeLabyrinth()
        {
            CameraFraming framing = Create(20);
            float distance = 0;
            for (int i = 0; i < 40; i++)
            {
                framing.Zoom(-1, new Vector2(300, 100), ScreenHeight);
                Assert.That(framing.Distance, Is.GreaterThanOrEqualTo(distance), "oddalanie nigdy nie zawraca");
                distance = framing.Distance;
            }
            Assert.AreEqual(400, framing.Size, 0.01f);
            Assert.AreEqual(60, framing.Pitch, 0.01f);
            Assert.AreEqual(90, framing.Yaw, 0.01f);
            Assert.That(framing.Focus.magnitude, Is.LessThan(0.01f));
        }

        [Test]
        public void WheelOutAndBackIn_ReturnsToSettlement()
        {
            CameraFraming framing = Create(20);
            for (int i = 0; i < 40; i++)
                framing.Zoom(-1, Vector2.zero, ScreenHeight);
            for (int i = 0; i < 60; i++)
                framing.Zoom(1, Vector2.zero, ScreenHeight);
            Assert.AreEqual(10, framing.Size, 0.001f);
            Assert.AreEqual(135, framing.Yaw, 0.001f);
        }

        [Test]
        public void Flight_ArrivesExactlyAndReportsIt()
        {
            CameraFraming framing = Create(24);
            int steps = 0;
            while (!framing.FlyTowards(Vector2.zero, 400, 0.1f))
                Assert.That(++steps, Is.LessThan(200));
            Assert.AreEqual(400, framing.Size, 0.001f);
            while (!framing.FlyTowards(new Vector2(5, -3), 24, 0.1f))
                Assert.That(++steps, Is.LessThan(400));
            Assert.AreEqual(24, framing.Size, 0.001f);
            Assert.That(Vector2.Distance(new Vector2(5, -3), framing.Focus), Is.LessThan(0.001f));
        }
    }
}
