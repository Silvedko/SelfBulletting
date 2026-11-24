using System.Collections.Generic;
using NUnit.Framework;
using SelfBulletting.Configs;
using SelfBulletting.Configs.Modes;
using SelfBulletting.Gameplay.Paths;
using SelfBulletting.Gameplay.Shields;
using UnityEngine;

namespace SelfBulletting.Tests.Gameplay
{
    /// <summary>
    /// Where the electric shields stand: a 12 × 24 m field with a straight path up its middle, a 1.5 m ball and
    /// shields that fit in a 0.6 m circle.
    /// </summary>
    public sealed class ElectricShieldTests
    {
        private const float BallRadius = 1.5f;
        private const float Footprint = 0.6f;
        private const float PathClearance = 0.5f;
        private const float EndClearRadius = 2.5f;
        private const float Spacing = 1f;
        private const int Seed = 42;

        private static readonly Rect Field = new Rect(0f, 0f, 12f, 24f);
        private static readonly GroundPath Path = GroundPath.Straight(new Vector3(6f, 0f, 1f), new Vector3(6f, 0f, 23f));

        private readonly List<Pose> _poses = new List<Pose>();

        [Test]
        public void Place_PutsEveryShieldWhenTheFieldHasRoom()
        {
            Assert.AreEqual(4, CreatePlacement(4).Place(Seed, _poses));
            Assert.AreEqual(4, _poses.Count);
        }

        [Test]
        public void Place_KeepsTheStripOfTheFullBallClear()
        {
            CreatePlacement(8).Place(Seed, _poses);

            foreach (Pose pose in _poses)
            {
                Assert.GreaterOrEqual(Path.FlatDistanceTo(pose.position), BallRadius + PathClearance + Footprint);
            }
        }

        [Test]
        public void Place_KeepsAwayFromTheEndsAndFromEachOther()
        {
            CreatePlacement(8).Place(Seed, _poses);

            for (int i = 0; i < _poses.Count; i++)
            {
                Vector3 position = _poses[i].position;
                Assert.GreaterOrEqual(FlatDistance(position, Path.Start), EndClearRadius + Footprint);
                Assert.GreaterOrEqual(FlatDistance(position, Path.Finish), EndClearRadius + Footprint);

                for (int j = i + 1; j < _poses.Count; j++)
                {
                    Assert.GreaterOrEqual(FlatDistance(position, _poses[j].position), Footprint * 2f + Spacing);
                }
            }
        }

        [Test]
        public void Place_StaysInsideTheField()
        {
            CreatePlacement(8).Place(Seed, _poses);

            foreach (Pose pose in _poses)
            {
                Assert.GreaterOrEqual(pose.position.x - Footprint, Field.xMin);
                Assert.LessOrEqual(pose.position.x + Footprint, Field.xMax);
                Assert.GreaterOrEqual(pose.position.z - Footprint, Field.yMin);
                Assert.LessOrEqual(pose.position.z + Footprint, Field.yMax);
            }
        }

        [Test]
        public void Place_SameSeed_SameShields()
        {
            CreatePlacement(5).Place(Seed, _poses);
            var first = new List<Pose>(_poses);

            CreatePlacement(5).Place(Seed, _poses);

            CollectionAssert.AreEqual(first, _poses);
        }

        [Test]
        public void Place_NoRoomBesideThePath_PlacesNothing()
        {
            var narrowField = new Rect(4f, 0f, 4f, 24f);
            var placement = new ShieldPlacement(narrowField, Path, CreateSettings(3), BallRadius, Footprint);

            Assert.AreEqual(0, placement.Place(Seed, _poses));
        }

        [Test]
        public void Place_NoShieldsInTheConfig_PlacesNothing()
        {
            Assert.AreEqual(0, CreatePlacement(0).Place(Seed, _poses));
        }

        [Test]
        public void GetSeed_DependsOnlyOnTheLevelName()
        {
            Assert.AreEqual(ShieldPlacement.GetSeed("Level_02"), ShieldPlacement.GetSeed("Level_02"));
            Assert.AreNotEqual(ShieldPlacement.GetSeed("Level_02"), ShieldPlacement.GetSeed("Level_03"));
        }

        [Test]
        public void ModeConfigs_ClassicHasNoShields_TheAimModesHave()
        {
            var classic = ScriptableObject.CreateInstance<ClassicModeConfig>();
            var slingshot = ScriptableObject.CreateInstance<SlingshotModeConfig>();
            var arrow = ScriptableObject.CreateInstance<ArrowModeConfig>();
            var hose = ScriptableObject.CreateInstance<HoseModeConfig>();
            try
            {
                Assert.IsFalse(classic.ElectricShields.HasShields);
                Assert.IsTrue(slingshot.ElectricShields.HasShields);
                Assert.IsTrue(arrow.ElectricShields.HasShields);
                Assert.IsTrue(hose.ElectricShields.HasShields);
            }
            finally
            {
                Object.DestroyImmediate(classic);
                Object.DestroyImmediate(slingshot);
                Object.DestroyImmediate(arrow);
                Object.DestroyImmediate(hose);
            }
        }

        private static ShieldPlacement CreatePlacement(int count) =>
            new ShieldPlacement(Field, Path, CreateSettings(count), BallRadius, Footprint);

        private static ElectricShieldSettings CreateSettings(int count) =>
            new ElectricShieldSettings(count, damagePercent: 5f, PathClearance, EndClearRadius, Spacing);

        private static float FlatDistance(Vector3 left, Vector3 right) =>
            new Vector2(left.x - right.x, left.z - right.z).magnitude;
    }
}
