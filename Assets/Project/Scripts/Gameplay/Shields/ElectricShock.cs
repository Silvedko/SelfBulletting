using System.Collections.Generic;
using SelfBulletting.Gameplay.Ball;
using SelfBulletting.Gameplay.Levels;
using SelfBulletting.Gameplay.Presentation;
using SelfBulletting.Gameplay.Scanning;
using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// The ball pays for every direct hit on an electric shield: a shot or a drop that touches the shield's collider
    /// takes the damage of the mode off the ball. The damage radius of a shot never counts, only the shot itself.
    /// The ball never gets below its critical size, so a shock can leave it there and the round is lost as usual.
    /// Every hit is shown: a bolt from the shield to the ball, the ball flashes, the shield sparks, it crackles and
    /// the phone buzzes.
    /// </summary>
    public sealed class ElectricShock
    {
        private readonly Level _level;
        private readonly BallModel _ball;
        private readonly ObstacleScanner _scanner;
        private readonly float _damagePercent;
        private readonly Vector3 _ballGroundPoint;
        private readonly GameViews _views;
        private readonly ShockFeedback _feedback;
        private readonly List<Collider> _colliders = new List<Collider>();

        /// <param name="damagePercent">What one hit takes from the ball, % of R0.</param>
        /// <param name="ballGroundPoint">Ground point under the ball: it stands there for as long as it can be shocked.</param>
        public ElectricShock(Level level, BallModel ball, ObstacleScanner scanner, float damagePercent,
            Vector3 ballGroundPoint, GameViews views, ShockFeedback feedback)
        {
            _level = level;
            _ball = ball;
            _scanner = scanner;
            _damagePercent = Mathf.Max(0f, damagePercent);
            _ballGroundPoint = ballGroundPoint;
            _views = views;
            _feedback = feedback;
        }

        /// <summary>Hose: a drop stopped on <paramref name="touched"/>.</summary>
        /// <returns>True when it was a shield and the ball was shocked.</returns>
        public bool TryShock(Collider touched)
        {
            if (!_level.TryGetShield(touched, out ElectricShield shield))
            {
                return false;
            }

            Shock(shield);
            return true;
        }

        /// <summary>
        /// Aim modes: the shot ball landed with its centre at <paramref name="center"/>. Every shield it touches is one hit.
        /// </summary>
        /// <param name="shotRadius">The shot ball itself, meters; not its damage radius.</param>
        /// <returns>True when the shot touched a shield and the ball was shocked.</returns>
        public bool TryShockAt(Vector3 center, float shotRadius)
        {
            bool isShocked = false;
            _scanner.FindInRadius(center, shotRadius, _colliders);
            foreach (Collider collider in _colliders)
            {
                isShocked |= TryShock(collider);
            }

            return isShocked;
        }

        private void Shock(ElectricShield shield)
        {
            _ball.Spend(_damagePercent);

            float ballRadius = _ball.WorldRadius;
            Vector3 ballCenter = _ballGroundPoint + Vector3.up * ballRadius;
            _views.Shock.PlayShock(shield.GetStrikePoint(ballCenter), ballCenter, ballRadius);
            _views.Ball.PlayShock();
            shield.Shock();
            _feedback.Play();
        }
    }
}
