using NUnit.Framework;
using UnityEngine;
using World;

namespace Tests
{
    public class CameraFramingTests
    {
        private const float ScreenHeight = 1000;
        private static readonly CameraLimits Limits = new CameraLimits { MapHalfSide = 60, MinSize = 10, MaxSize = 40, ZoomStep = 0.5f };

        // Kamera patrząca na północ pod kątem 30 stopni: metr w głąb ma na ekranie połowę wysokości metra w bok.
        private static CameraFraming Create(float size = 20, float yaw = 0)
        {
            return new CameraFraming(Limits, 30, yaw, Vector2.zero, size);
        }

        private static void AssertPoint(Vector2 expected, Vector2 actual)
        {
            Assert.That(Vector2.Distance(expected, actual), Is.LessThan(0.001f), $"{expected} != {actual}");
        }

        [Test]
        public void Pan_FullScreenHeight_MovesByVisibleGround()
        {
            CameraFraming right = Create();
            right.Pan(new Vector2(ScreenHeight / 4, 0), ScreenHeight);
            AssertPoint(new Vector2(10, 0), right.Focus);

            CameraFraming up = Create();
            up.Pan(new Vector2(0, ScreenHeight / 4), ScreenHeight);
            AssertPoint(new Vector2(0, 20), up.Focus);
        }

        [Test]
        public void Pan_TurnedCamera_FollowsScreenDirections()
        {
            CameraFraming framing = Create(yaw: 180);
            framing.Pan(new Vector2(ScreenHeight / 4, 0), ScreenHeight);
            AssertPoint(new Vector2(-10, 0), framing.Focus);
        }

        [Test]
        public void Pan_BeyondMap_StopsAtEdge()
        {
            CameraFraming framing = Create();
            framing.Pan(new Vector2(100000, -100000), ScreenHeight);
            AssertPoint(new Vector2(40, -40), framing.Focus);
        }

        [Test]
        public void Zoom_In_KeepsPointUnderCursor()
        {
            CameraFraming framing = Create();
            framing.Zoom(1, new Vector2(250, 0), ScreenHeight);
            Assert.AreEqual(10, framing.Size, 0.001f);
            // Pod kursorem był punkt 10 m w prawo; przy połowie kadru kursor pokazuje 5 m od nowego środka.
            AssertPoint(new Vector2(5, 0), framing.Focus);
        }

        [Test]
        public void Zoom_BeyondLimits_IsClampedAndDoesNotMove()
        {
            CameraFraming closest = Create(10);
            closest.Zoom(5, new Vector2(300, 200), ScreenHeight);
            Assert.AreEqual(10, closest.Size);
            AssertPoint(Vector2.zero, closest.Focus);

            CameraFraming widest = Create(40);
            widest.Zoom(-5, Vector2.zero, ScreenHeight);
            Assert.AreEqual(40, widest.Size);
        }

        [Test]
        public void Zoom_OutAtEdge_PullsFocusBackToMap()
        {
            CameraFraming framing = Create(10);
            framing.Pan(new Vector2(100000, 0), ScreenHeight);
            framing.Zoom(-2, Vector2.zero, ScreenHeight);
            AssertPoint(new Vector2(20, 0), framing.Focus);
        }
    }
}
