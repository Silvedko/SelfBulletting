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
    /// The Hose bonus for fires put out together, with the default configs: a 300 ms window and the tiers
    /// 2 fires ×1.5, 3 fires ×2, 5 fires ×3. Every fire is worth 10 points.
    /// </summary>
    public sealed class ExtinguishBonusTests
    {
        private const float Tolerance = 0.0001f;
        private const float Window = 0.3f;
        private const float InsideWindow = 0.1f;

        private DefaultBonusService _defaults;
        private IBonusService _service;
        private ScoreCounter _score;
        private RoundBonus _bonus;

        [SetUp]
        public void SetUp()
        {
            _defaults = new DefaultBonusService();
            _service = _defaults.Service;
            _score = new ScoreCounter(new ScoreSettings(10, 100), _service.HasBonus(GameMode.Hose));
            _bonus = new RoundBonus(_service, GameMode.Hose, _score);
        }

        [TearDown]
        public void TearDown()
        {
            _defaults.Dispose();
        }

        [Test]
        public void Service_OnlyTheHoseHasTheBonus()
        {
            Assert.IsTrue(_service.HasExtinguishBonus(GameMode.Hose));
            Assert.IsFalse(_service.HasExtinguishBonus(GameMode.Classic));
            Assert.IsFalse(_service.HasExtinguishBonus(GameMode.Slingshot));
            Assert.IsFalse(_service.HasExtinguishBonus(GameMode.Arrow));
        }

        [Test]
        public void Service_ReadsTheWindowOfTheMode()
        {
            Assert.AreEqual(Window, _service.GetExtinguishWindowSeconds(GameMode.Hose), Tolerance);
        }

        [TestCase(1, 1f, 0)]
        [TestCase(2, 1.5f, 1)]
        [TestCase(4, 2f, 2)]
        [TestCase(7, 3f, 3)]
        public void Service_AppliesTheHighestTierReached(int fires, float multiplier, int level)
        {
            BonusTier tier = _service.GetExtinguishBonus(GameMode.Hose, fires);

            Assert.AreEqual(multiplier, tier.Multiplier, Tolerance);
            Assert.AreEqual(level, tier.Level);
        }

        [Test]
        public void Service_ModeWithoutTheBonus_ReachesNoTier()
        {
            Assert.IsFalse(_service.GetExtinguishBonus(GameMode.Classic, 10).IsReached);
        }

        [Test]
        public void Burst_TwoFiresInsideTheWindow_PaysOnceTheWindowHasPassed()
        {
            _bonus.AddFire(0f, new Vector3(0f, 0f, 0f));
            _bonus.AddFire(InsideWindow, new Vector3(2f, 0f, 4f));

            Assert.IsFalse(_bonus.TryCloseBurst(InsideWindow, out _));
            Assert.IsTrue(_bonus.TryCloseBurst(Window, out BonusAward award));
            Assert.AreEqual(2, award.Obstacles);
            Assert.AreEqual(1.5f, award.Tier.Multiplier, Tolerance);
            Assert.AreEqual(new Vector3(1f, 0f, 2f), award.Center);
            Assert.AreEqual(10, award.Points);
            Assert.AreEqual(10, _score.Summary.ComboBonus);
        }

        [Test]
        public void Burst_PaysWhatTheMultiplierAddsOnTopOfTheBasePoints()
        {
            for (int i = 0; i < 3; i++)
            {
                _score.AddObstacles(1);
                _bonus.AddFire(0f, Vector3.zero);
            }

            Assert.IsTrue(_bonus.TryCloseBurst(Window, out BonusAward award));
            Assert.AreEqual(30, award.Points);
            Assert.AreEqual(30, _score.Summary.BasePoints);
            Assert.AreEqual(30, _score.Summary.ComboBonus);
            Assert.AreEqual(60, _score.Summary.Total);
        }

        [Test]
        public void Burst_PaysOnlyOnce()
        {
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(0f, Vector3.zero);

            Assert.IsTrue(_bonus.TryCloseBurst(Window, out _));
            Assert.IsFalse(_bonus.TryCloseBurst(Window * 2f, out _));
            Assert.IsFalse(_bonus.TryCloseBurstNow(out _));
            Assert.AreEqual(10, _score.Summary.ComboBonus);
        }

        [Test]
        public void Burst_SingleFire_PaysNothing()
        {
            _bonus.AddFire(0f, Vector3.zero);

            Assert.IsFalse(_bonus.TryCloseBurst(Window, out _));
            Assert.AreEqual(0, _score.Summary.ComboBonus);
        }

        [Test]
        public void Burst_FireAfterTheWindow_StartsANewBurst()
        {
            _bonus.AddFire(0f, Vector3.zero);
            Assert.IsFalse(_bonus.TryCloseBurst(Window, out _));

            _bonus.AddFire(Window, Vector3.zero);
            _bonus.AddFire(Window + InsideWindow, Vector3.zero);

            Assert.IsTrue(_bonus.TryCloseBurst(Window * 2f, out BonusAward award));
            Assert.AreEqual(2, award.Obstacles);
        }

        [Test]
        public void Burst_TurnOver_ClosesInsideTheWindow()
        {
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(0f, Vector3.zero);

            Assert.IsTrue(_bonus.TryCloseBurstNow(out BonusAward award));
            Assert.AreEqual(3, award.Obstacles);
            Assert.AreEqual(2, award.Tier.Level);
        }

        [Test]
        public void Burst_Interrupted_PaysNothing()
        {
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(InsideWindow, Vector3.zero);

            Assert.IsTrue(_bonus.Interrupt());
            Assert.IsFalse(_bonus.TryCloseBurst(Window, out _));
            Assert.IsFalse(_bonus.TryCloseBurstNow(out _));
            Assert.AreEqual(0, _score.Summary.ComboBonus);
        }

        [Test]
        public void Burst_FireAfterAnInterrupt_StartsANewBurst()
        {
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.AddFire(0f, Vector3.zero);
            _bonus.Interrupt();

            _bonus.AddFire(InsideWindow, Vector3.zero);
            _bonus.AddFire(InsideWindow, Vector3.zero);

            Assert.IsTrue(_bonus.TryCloseBurstNow(out BonusAward award));
            Assert.AreEqual(2, award.Obstacles);
        }

        [Test]
        public void Burst_InterruptWithoutAnOpenBurst_ChangesNothing()
        {
            Assert.IsFalse(_bonus.Interrupt());
        }

        [Test]
        public void Burst_ModeWithoutTheBonus_NeverPays()
        {
            var classic = new RoundBonus(_service, GameMode.Classic, _score);
            classic.AddFire(0f, Vector3.zero);
            classic.AddFire(0f, Vector3.zero);

            Assert.IsFalse(classic.TryCloseBurst(Window, out _));
            Assert.IsFalse(classic.TryCloseBurstNow(out _));
            Assert.IsFalse(classic.Interrupt());
        }

        [Test]
        public void Shot_TheHoseHasNoShotCombo()
        {
            _bonus.BeginShot();

            Assert.IsFalse(_bonus.TryEndShot(12, Vector3.zero, out _));
            Assert.AreEqual(0, _score.Summary.ComboBonus);
        }
    }
}
