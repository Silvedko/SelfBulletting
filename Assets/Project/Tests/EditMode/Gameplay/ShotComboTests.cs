using System;
using NUnit.Framework;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Bonus;
using SelfBulletting.Gameplay.Modes;
using SelfBulletting.Gameplay.Score;
using SelfBulletting.Infrastructure.Services.Bonus;
using UnityEngine;

namespace SelfBulletting.Tests.Gameplay
{
    /// <summary>
    /// The combo of the modes that shoot, with the default configs: 3 obstacles ×1.5, 6 ×2, 10 ×3.
    /// Every obstacle is worth 10 points.
    /// </summary>
    public sealed class ShotComboTests
    {
        private const float Tolerance = 0.0001f;

        private DefaultBonusService _defaults;
        private IBonusService _service;
        private ScoreCounter _score;
        private RoundBonus _bonus;

        [SetUp]
        public void SetUp()
        {
            _defaults = new DefaultBonusService();
            _service = _defaults.Service;
            _score = new ScoreCounter(new ScoreSettings(10, pointsPerRemainingPercent: 30),
                _service.HasBonus(GameMode.Slingshot));
            _bonus = new RoundBonus(_service, GameMode.Slingshot, _score);
        }

        [TearDown]
        public void TearDown()
        {
            _defaults.Dispose();
        }

        [Test]
        public void Service_TheModesThatShootHaveTheCombo()
        {
            Assert.IsTrue(_service.HasShotCombo(GameMode.Classic));
            Assert.IsTrue(_service.HasShotCombo(GameMode.Slingshot));
            Assert.IsTrue(_service.HasShotCombo(GameMode.Arrow));
            Assert.IsFalse(_service.HasShotCombo(GameMode.Hose));
        }

        [Test]
        public void Service_EveryModeHasABonus()
        {
            foreach (GameMode mode in Enum.GetValues(typeof(GameMode)))
            {
                Assert.IsTrue(_service.HasBonus(mode), mode.ToString());
            }
        }

        [TestCase(2, 1f, 0)]
        [TestCase(3, 1.5f, 1)]
        [TestCase(6, 2f, 2)]
        [TestCase(25, 3f, 3)]
        public void Service_AppliesTheHighestTierReached(int obstacles, float multiplier, int level)
        {
            BonusTier tier = _service.GetShotCombo(GameMode.Classic, obstacles);

            Assert.AreEqual(multiplier, tier.Multiplier, Tolerance);
            Assert.AreEqual(level, tier.Level);
        }

        [Test]
        public void Service_TheHoseReachesNoComboTier()
        {
            Assert.IsFalse(_service.GetShotCombo(GameMode.Hose, 25).IsReached);
        }

        [Test]
        public void Tiers_Unsorted_StillPickTheHighestReachedTier()
        {
            var tiers = new[] { new ComboTier(10, 3f), new ComboTier(3, 1.5f), new ComboTier(6, 2f) };

            Assert.AreEqual(2f, ComboTiers.GetMultiplier(tiers, 7), Tolerance);
            Assert.AreEqual(2, ComboTiers.GetLevel(tiers, 7));
        }

        [Test]
        public void Shot_BelowTheFirstTier_PaysNothing()
        {
            Assert.IsFalse(PlayShot(2, out _));
            Assert.AreEqual(20, _score.Summary.BasePoints);
            Assert.AreEqual(0, _score.Summary.ComboBonus);
        }

        [Test]
        public void Shot_FromThreeObstacles_PaysTheFirstTier()
        {
            var impactPoint = new Vector3(1f, 0f, 5f);
            _bonus.BeginShot();

            Assert.IsTrue(_bonus.TryEndShot(3, impactPoint, out BonusAward award));
            Assert.AreEqual(15, award.Points);
            Assert.AreEqual(1.5f, award.Tier.Multiplier, Tolerance);
            Assert.AreEqual(1, award.Tier.Level);
            Assert.AreEqual(3, award.Obstacles);
            Assert.AreEqual(impactPoint, award.Center);
            Assert.AreEqual(15, _score.Summary.ComboBonus);
        }

        [Test]
        public void Shot_AboveAllTiers_PaysTheHighestTier()
        {
            Assert.IsTrue(PlayShot(12, out BonusAward award));
            Assert.AreEqual(240, award.Points);
            Assert.AreEqual(3, award.Tier.Level);
        }

        [Test]
        public void Shot_Interrupted_CountsAtFaceValue()
        {
            _bonus.BeginShot();
            Assert.IsTrue(_bonus.Interrupt());
            _score.AddObstacles(6);

            Assert.IsFalse(_bonus.TryEndShot(6, Vector3.zero, out _));
            Assert.AreEqual(60, _score.Summary.BasePoints);
            Assert.AreEqual(0, _score.Summary.ComboBonus);
        }

        [Test]
        public void Shot_AfterAnInterruptedOne_PaysAgain()
        {
            _bonus.BeginShot();
            _bonus.Interrupt();
            _bonus.TryEndShot(6, Vector3.zero, out _);

            Assert.IsTrue(PlayShot(3, out BonusAward award));
            Assert.AreEqual(15, award.Points);
        }

        [Test]
        public void Interrupt_WithoutAShotInFlight_ChangesNothing()
        {
            Assert.IsFalse(_bonus.Interrupt());
            Assert.IsTrue(PlayShot(3, out _));
        }

        [Test]
        public void Interrupt_Twice_InterruptsOnce()
        {
            _bonus.BeginShot();

            Assert.IsTrue(_bonus.Interrupt());
            Assert.IsFalse(_bonus.Interrupt());
        }

        [Test]
        public void Shot_NegativeObstacles_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _bonus.TryEndShot(-1, Vector3.zero, out _));
        }

        [Test]
        public void Summary_AccumulatesAllShots()
        {
            PlayShot(2, out _);
            PlayShot(3, out _);

            ScoreSummary summary = _score.Summary;
            Assert.AreEqual(5, summary.DestroyedObstacles);
            Assert.AreEqual(50, summary.BasePoints);
            Assert.AreEqual(15, summary.ComboBonus);
            Assert.AreEqual(65, summary.Total);
            Assert.IsTrue(summary.HasCombo);
        }

        // As the shot strategy does it: base points first, then the combo on top.
        private bool PlayShot(int destroyedObstacles, out BonusAward award)
        {
            _bonus.BeginShot();
            _score.AddObstacles(destroyedObstacles);
            return _bonus.TryEndShot(destroyedObstacles, Vector3.zero, out award);
        }
    }
}
