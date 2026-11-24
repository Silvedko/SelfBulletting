using System;
using NUnit.Framework;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Score;

namespace SelfBulletting.Tests.Gameplay
{
    /// <summary>The counter only adds up points; the bonuses are decided by <c>RoundBonus</c> (ShotComboTests, ExtinguishBonusTests).</summary>
    public sealed class ScoreCounterTests
    {
        private ScoreCounter _counter;

        [SetUp]
        public void SetUp()
        {
            _counter = new ScoreCounter(new ScoreSettings(10, pointsPerRemainingPercent: 30), hasBonus: true);
        }

        [Test]
        public void AddObstacles_CountsEveryObstacleAtFaceValue()
        {
            Assert.AreEqual(30, _counter.AddObstacles(3));
            Assert.AreEqual(10, _counter.AddObstacles(1));

            ScoreSummary summary = _counter.Summary;
            Assert.AreEqual(4, summary.DestroyedObstacles);
            Assert.AreEqual(40, summary.BasePoints);
            Assert.AreEqual(0, summary.ComboBonus);
        }

        [Test]
        public void AddObstacles_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _counter.AddObstacles(-1));
        }

        [Test]
        public void AddBonus_GoesToTheComboLineAndTheTotal()
        {
            _counter.AddObstacles(3);
            _counter.AddBonus(15);
            _counter.AddBonus(5);

            ScoreSummary summary = _counter.Summary;
            Assert.AreEqual(30, summary.BasePoints);
            Assert.AreEqual(20, summary.ComboBonus);
            Assert.AreEqual(50, summary.Total);
        }

        [Test]
        public void AddBonus_Negative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _counter.AddBonus(-1));
        }

        [Test]
        public void Summary_KeepsTheComboLineOnlyInAModeWithABonus()
        {
            var withoutBonus = new ScoreCounter(new ScoreSettings(10, 100));

            Assert.IsTrue(_counter.Summary.HasCombo);
            Assert.IsFalse(withoutBonus.Summary.HasCombo);
        }

        [Test]
        public void AwardHealthBonus_PaysForEveryRemainingPercentAndAddsToTotal()
        {
            _counter.AddObstacles(3);
            _counter.AddBonus(15);

            int bonus = _counter.AwardHealthBonus(25f);

            Assert.AreEqual(750, bonus);
            Assert.AreEqual(750, _counter.Summary.HealthBonus);
            Assert.AreEqual(30 + 15 + 750, _counter.Summary.Total);
        }

        [Test]
        public void AwardHealthBonus_CalledAgain_ReplacesBonus()
        {
            _counter.AwardHealthBonus(25f);
            _counter.AwardHealthBonus(0f);

            Assert.AreEqual(0, _counter.Summary.HealthBonus);
        }
    }
}
