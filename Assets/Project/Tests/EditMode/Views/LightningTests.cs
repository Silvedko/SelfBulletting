using System;
using NUnit.Framework;
using SelfBulletting.Views.Shock;
using UnityEngine;

namespace SelfBulletting.Tests.Views
{
    /// <summary>
    /// The logic behind the shock lightning, without rendering: the jagged shape, the life of a bolt, the fixed pool
    /// of bolts and where a bolt lands on the ball.
    /// </summary>
    public sealed class LightningTests
    {
        private const float Tolerance = 1e-4f;
        private const int Seed = 7;

        private static readonly Vector3 From = new Vector3(1f, 1.2f, 2f);
        private static readonly Vector3 To = new Vector3(4f, 1.5f, 6f);

        [Test]
        public void Build_KeepsBothEndsExactly()
        {
            var points = new Vector3[10];

            new LightningShape(Seed).Build(From, To, points, 0.4f);

            Assert.AreEqual(From, points[0]);
            Assert.AreEqual(To, points[points.Length - 1]);
        }

        [Test]
        public void Build_NoPointStraysFurtherThanTheAmplitude()
        {
            const float amplitude = 0.4f;
            var points = new Vector3[12];
            var shape = new LightningShape(Seed);

            for (int run = 0; run < 50; run++)
            {
                shape.Build(From, To, points, amplitude);
                foreach (Vector3 point in points)
                {
                    // Pushed along two directions across the bolt, each by up to the amplitude.
                    Assert.LessOrEqual(DistanceToLine(point), amplitude * Mathf.Sqrt(2f) + Tolerance);
                }
            }
        }

        [Test]
        public void Build_PointsGoForwardFromOneEndToTheOther()
        {
            var points = new Vector3[12];
            var shape = new LightningShape(Seed);
            Vector3 axis = (To - From).normalized;

            for (int run = 0; run < 50; run++)
            {
                shape.Build(From, To, points, 0.4f);
                for (int i = 1; i < points.Length; i++)
                {
                    Assert.Greater(Vector3.Dot(points[i] - points[i - 1], axis), 0f);
                }
            }
        }

        [Test]
        public void Build_ZeroAmplitude_IsAStraightLine()
        {
            var points = new Vector3[8];

            new LightningShape(Seed).Build(From, To, points, 0f);

            foreach (Vector3 point in points)
            {
                Assert.AreEqual(0f, DistanceToLine(point), Tolerance);
            }
        }

        [Test]
        public void Build_ZeroLength_GivesNoNaN()
        {
            var points = new Vector3[6];

            new LightningShape(Seed).Build(From, From, points, 0.3f);

            foreach (Vector3 point in points)
            {
                Assert.IsFalse(float.IsNaN(point.x) || float.IsNaN(point.y) || float.IsNaN(point.z));
            }
        }

        [Test]
        public void Build_NewShapeEveryTime_SameSeedSameShapes()
        {
            var first = new Vector3[10];
            var second = new Vector3[10];
            var shape = new LightningShape(Seed);

            shape.Build(From, To, first, 0.4f);
            shape.Build(From, To, second, 0.4f);
            CollectionAssert.AreNotEqual(first, second);

            var again = new Vector3[10];
            new LightningShape(Seed).Build(From, To, again, 0.4f);
            CollectionAssert.AreEqual(first, again);
        }

        [Test]
        public void BuildBranch_ForksOffAnInnerPointAndIsNoLongerThanAsked()
        {
            const float length = 1.5f;
            var bolt = new Vector3[10];
            var branch = new Vector3[5];
            var shape = new LightningShape(Seed);

            for (int run = 0; run < 50; run++)
            {
                shape.Build(From, To, bolt, 0.4f);
                shape.BuildBranch(bolt, branch, length, 0.1f);

                int fork = Array.IndexOf(bolt, branch[0]);
                Assert.That(fork, Is.InRange(1, bolt.Length - 2));
                float branchLength = Vector3.Distance(branch[0], branch[branch.Length - 1]);
                Assert.That(branchLength, Is.InRange(length * 0.5f - Tolerance, length + Tolerance));
            }
        }

        [Test]
        public void Life_NotStarted_IsDark()
        {
            var life = new LightningLife(0.25f, 0.0625f, 0f);

            Assert.IsFalse(life.IsAlive);
            Assert.AreEqual(0f, life.Intensity);
            Assert.IsFalse(life.Tick(0.1f));
        }

        [Test]
        public void Life_StrikesAtFullBrightnessAndFadesOut()
        {
            var life = new LightningLife(0.25f, 0.0625f, 0f);
            life.Start();
            Assert.AreEqual(1f, life.Intensity);

            float previous = life.Intensity;
            while (life.IsAlive)
            {
                life.Tick(0.03125f);
                Assert.Less(life.Intensity, previous);
                previous = life.Intensity;
            }

            Assert.AreEqual(0f, life.Intensity);
        }

        [Test]
        public void Life_AsksForANewShapeEveryReshapeInterval()
        {
            var life = new LightningLife(0.25f, 0.0625f, 0f);
            life.Start();

            int reshapes = 0;
            for (int frame = 0; frame < 20; frame++)
            {
                if (life.Tick(0.03125f))
                {
                    reshapes++;
                }
            }

            // New shapes at 0.0625, 0.125 and 0.1875 s; at 0.25 s the bolt is gone.
            Assert.AreEqual(3, reshapes);
            Assert.IsFalse(life.IsAlive);
        }

        [Test]
        public void Life_EveryOtherShapeIsDimmer()
        {
            var life = new LightningLife(1f, 0.25f, 0.5f);
            life.Start();

            life.Tick(0.25f);

            Assert.AreEqual(0.75f * 0.5f, life.Intensity, Tolerance);
        }

        [Test]
        public void Life_StopAndRestart()
        {
            var life = new LightningLife(0.25f, 0.0625f, 0f);
            life.Start();
            life.Tick(0.125f);

            life.Stop();
            Assert.IsFalse(life.IsAlive);

            life.Start();
            Assert.IsTrue(life.IsAlive);
            Assert.AreEqual(1f, life.Intensity);
        }

        [Test]
        public void Pool_HandsOutEveryFreeSlotFirst()
        {
            var pool = new SlotPool(3);

            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, new[] { pool.Take(), pool.Take(), pool.Take() });
            Assert.AreEqual(3, pool.BusyCount);
        }

        [Test]
        public void Pool_Full_TakesTheOldestSlotAgain()
        {
            var pool = new SlotPool(3);
            int first = pool.Take();
            int second = pool.Take();
            pool.Take();

            Assert.AreEqual(first, pool.Take());
            Assert.AreEqual(second, pool.Take());
            Assert.AreEqual(3, pool.BusyCount);
        }

        [Test]
        public void Pool_ReleasedSlotIsTakenBeforeAnyBusyOne()
        {
            var pool = new SlotPool(3);
            pool.Take();
            int middle = pool.Take();
            pool.Take();

            pool.Release(middle);

            Assert.IsFalse(pool.IsBusy(middle));
            Assert.AreEqual(middle, pool.Take());
            Assert.IsTrue(pool.IsBusy(middle));
        }

        [Test]
        public void Pool_NeedsAtLeastOneSlot()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotPool(0));
        }

        [Test]
        public void BallStrikePoint_IsOnTheSurfaceFacingTheSource()
        {
            var center = new Vector3(0f, 1f, 0f);
            var from = new Vector3(4f, 1f, 3f);

            Vector3 point = BallStrikePoint.Get(from, center, 1f);

            Assert.AreEqual(1f, Vector3.Distance(point, center), Tolerance);
            Assert.AreEqual(0f, Vector3.Angle(point - center, from - center), 0.01f);
        }

        [Test]
        public void BallStrikePoint_SourceInsideTheBall_LandsOnTop()
        {
            var center = new Vector3(0f, 1f, 0f);

            Assert.AreEqual(new Vector3(0f, 2f, 0f), BallStrikePoint.Get(new Vector3(0.2f, 1f, 0f), center, 1f));
        }

        private static float DistanceToLine(Vector3 point)
        {
            Vector3 axis = (To - From).normalized;
            Vector3 offset = point - From;
            return (offset - axis * Vector3.Dot(offset, axis)).magnitude;
        }
    }
}
