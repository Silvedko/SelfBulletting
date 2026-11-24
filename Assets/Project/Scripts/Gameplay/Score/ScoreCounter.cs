using System;
using SelfBulletting.Configs;
using UnityEngine;

namespace SelfBulletting.Gameplay.Score
{
    /// <summary>
    /// Adds up the points of a round: the base points of every destroyed obstacle, the bonuses paid on top of them and,
    /// at the finish, a bonus for every percent of the ball that is left above the critical size. It decides no bonus
    /// itself: the combo and the Hose bonus come from the round's <c>RoundBonus</c>.
    /// </summary>
    public sealed class ScoreCounter
    {
        private readonly ScoreSettings _settings;
        private readonly bool _hasBonus;

        private int _destroyedObstacles;
        private int _basePoints;
        private int _comboBonus;
        private int _healthBonus;

        /// <param name="hasBonus">The mode pays a bonus (the combo or the Hose bonus), so the summary keeps the combo
        /// line.</param>
        public ScoreCounter(ScoreSettings settings, bool hasBonus = false)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _hasBonus = hasBonus;
        }

        public int PointsPerObstacle => _settings.PointsPerObstacle;

        public ScoreSummary Summary =>
            new ScoreSummary(_destroyedObstacles, _basePoints, _comboBonus, _healthBonus, _hasBonus);

        /// <summary>Obstacles were destroyed: each counts at face value.</summary>
        /// <returns>Their base points.</returns>
        public int AddObstacles(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Cannot destroy a negative number of obstacles.");
            }

            int points = count * _settings.PointsPerObstacle;
            _destroyedObstacles += count;
            _basePoints += points;
            return points;
        }

        /// <summary>A bonus on top of the base points: it goes to the combo line of the summary.</summary>
        public void AddBonus(int points)
        {
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "A bonus cannot take points away.");
            }

            _comboBonus += points;
        }

        /// <param name="remainderPercent">What is left of the ball above the critical size, % of R0.</param>
        /// <returns>The bonus. Awarded once, at the finish; a second call replaces it.</returns>
        public int AwardHealthBonus(float remainderPercent)
        {
            _healthBonus = Mathf.RoundToInt(Mathf.Max(0f, remainderPercent) * _settings.PointsPerRemainingPercent);
            return _healthBonus;
        }
    }
}
