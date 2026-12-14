using NUnit.Framework;
using Core;

namespace Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_GivesSameSequence()
        {
            var a = new SeededRandom(12345);
            var b = new SeededRandom(12345);
            for (int i = 0; i < 100; i++)
                Assert.AreEqual(a.NextInt(0, 1000), b.NextInt(0, 1000));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentSequences()
        {
            var a = new SeededRandom(1);
            var b = new SeededRandom(2);
            bool anyDifferent = false;
            for (int i = 0; i < 20; i++)
                if (a.NextInt(0, 1000) != b.NextInt(0, 1000))
                    anyDifferent = true;
            Assert.IsTrue(anyDifferent);
        }

        // Blokuje algorytm: seed z logu playtestu musi zawsze dawać tę samą grę.
        // Jeśli ten test padnie po zmianie generatora, stare seedy przestają odtwarzać błędy.
        [Test]
        public void NextInt_Seed42_GivesFixedSequence()
        {
            var r = new SeededRandom(42);
            int[] expected = { 741, 159, 278, 344, 38 };
            foreach (int value in expected)
                Assert.AreEqual(value, r.NextInt(0, 1000));
        }

        [Test]
        public void NextInt_NegativeSeed_GivesFixedSequence()
        {
            var r = new SeededRandom(-1);
            int[] expected = { 451, 379, 930 };
            foreach (int value in expected)
                Assert.AreEqual(value, r.NextInt(0, 1000));
        }

        [TestCase(3, 8)]
        [TestCase(-5, 5)]
        [TestCase(0, 1)]
        public void NextInt_StaysInRange(int min, int max)
        {
            var r = new SeededRandom(7);
            for (int i = 0; i < 1000; i++)
            {
                int v = r.NextInt(min, max);
                Assert.GreaterOrEqual(v, min);
                Assert.Less(v, max);
            }
        }

        [TestCase(5, 5)]
        [TestCase(5, 2)]
        public void NextInt_EmptyRange_ReturnsMin(int min, int max)
        {
            var r = new SeededRandom(7);
            Assert.AreEqual(min, r.NextInt(min, max));
        }

        [Test]
        public void NextInt_HitsBothEndsOfRange()
        {
            var r = new SeededRandom(11);
            bool sawMin = false, sawMax = false;
            for (int i = 0; i < 1000; i++)
            {
                int v = r.NextInt(0, 6);
                if (v == 0) sawMin = true;
                if (v == 5) sawMax = true;
            }
            Assert.IsTrue(sawMin && sawMax);
        }

        [Test]
        public void NextFloat_IsBetweenZeroInclusiveAndOneExclusive()
        {
            var r = new SeededRandom(3);
            for (int i = 0; i < 1000; i++)
            {
                float v = r.NextFloat();
                Assert.GreaterOrEqual(v, 0f);
                Assert.Less(v, 1f);
            }
        }

        [Test]
        public void Chance_ZeroNeverAndOneAlways()
        {
            var r = new SeededRandom(99);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsFalse(r.Chance(0f));
                Assert.IsTrue(r.Chance(1f));
            }
        }

        // 5% (ryzyko statusu za punkt) w 10 000 losowań: oczekiwane 500, przedział z dużym zapasem.
        [Test]
        public void Chance_FivePercent_HitsAboutFivePercentOfTimes()
        {
            var r = new SeededRandom(5);
            int hits = 0;
            for (int i = 0; i < 10000; i++)
                if (r.Chance(0.05f))
                    hits++;
            Assert.That(hits, Is.InRange(400, 600));
        }

        [Test]
        public void State_RestoredAfterDraws_RepeatsTheSameSequence()
        {
            var r = new SeededRandom(2024);
            r.NextInt(0, 100);
            ulong saved = r.State;

            int[] first = { r.NextInt(0, 1000), r.NextInt(0, 1000), r.NextInt(0, 1000) };
            r.State = saved;
            int[] again = { r.NextInt(0, 1000), r.NextInt(0, 1000), r.NextInt(0, 1000) };

            CollectionAssert.AreEqual(first, again);
        }

        [Test]
        public void State_CopiedToNewGenerator_ContinuesTheSameSequence()
        {
            var original = new SeededRandom(77);
            original.NextFloat();
            original.NextFloat();

            var loaded = new SeededRandom(77) { State = original.State };

            for (int i = 0; i < 10; i++)
                Assert.AreEqual(original.NextInt(0, 1000), loaded.NextInt(0, 1000));
        }
    }
}
