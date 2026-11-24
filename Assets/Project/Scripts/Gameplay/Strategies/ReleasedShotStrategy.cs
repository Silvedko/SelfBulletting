using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SelfBulletting.Gameplay.Aim;
using SelfBulletting.Gameplay.Ball;
using SelfBulletting.Gameplay.Bonus;
using SelfBulletting.Gameplay.Levels;
using SelfBulletting.Gameplay.Obstacles;
using SelfBulletting.Gameplay.Presentation;
using SelfBulletting.Gameplay.Score;
using SelfBulletting.Gameplay.Shields;
using SelfBulletting.Gameplay.Shot;
using SelfBulletting.Infrastructure.Services.Audio;
using UnityEngine;

namespace SelfBulletting.Gameplay.Strategies
{
    /// <summary>
    /// Classic, Slingshot and Arrow: one turn is one released shot. Aim → spend the mass → the shot rolls or flies →
    /// the infection wave → points and combo. Only the aiming differs between the modes. A lobbed shot that lands on an
    /// electric shield shocks the ball and interrupts its combo (<see cref="RoundBonus.Interrupt"/>); the infection wave
    /// still starts where it landed.
    /// </summary>
    public sealed class ReleasedShotStrategy : IShotStrategy
    {
        private readonly Level _level;
        private readonly BallModel _ball;
        private readonly ShotEconomy _economy;
        private readonly IShotAiming _aim;
        private readonly ObstacleCascade _cascade;
        private readonly ElectricShock _shock;
        private readonly ScoreCounter _score;
        private readonly RoundBonus _bonus;
        private readonly GameViews _views;
        private readonly IAudioService _audio;
        private readonly Action<Obstacle> _onObstacleDestroyed;

        public ReleasedShotStrategy(Level level, BallModel ball, ShotEconomy economy, IShotAiming aim,
            ObstacleCascade cascade, ElectricShock shock, ScoreCounter score, RoundBonus bonus, GameViews views,
            IAudioService audio)
        {
            _level = level;
            _ball = ball;
            _economy = economy;
            _aim = aim;
            _cascade = cascade;
            _shock = shock;
            _score = score;
            _bonus = bonus;
            _views = views;
            _audio = audio;
            _onObstacleDestroyed = ShowObstaclePoints;
        }

        public async UniTask PlayAsync(RaycastHit blocker, CancellationToken cancellationToken)
        {
            ShotMode mode = _economy.GetShotMode(_ball.RadiusPercent);
            FiredShot shot = await _aim.TakeShotAsync(mode, blocker, cancellationToken);

            _bonus.BeginShot();
            _ball.Spend(shot.Request.CostPercent);
            _audio.Play(SoundId.ShotFire);
            if (shot.IsLob)
            {
                await _views.Shot.LobAsync(shot.Lob.Arc, _economy.ShotSpeed, cancellationToken);
            }
            else
            {
                await _views.Shot.FlyAsync(shot.Target.ContactCenter, _economy.ShotSpeed, cancellationToken);
            }

            _views.Shot.Hide();
            if (shot.IsLob &&
                _shock.TryShockAt(shot.Lob.LandingCenter, _economy.GetShotWorldRadius(shot.Request.CostPercent)))
            {
                _bonus.Interrupt();
            }

            _level.TryGetObstacle(shot.DirectHit, out Obstacle directHit);
            int destroyed = await _cascade.RunAsync(shot.ImpactPoint, shot.Request.DamageWorldRadius, directHit,
                _onObstacleDestroyed, cancellationToken);
            _score.AddObstacles(destroyed);
            if (_bonus.TryEndShot(destroyed, shot.ImpactPoint, out BonusAward combo))
            {
                ShowCombo(combo);
            }

            // The HUD changes only once the shot is fully resolved, so it never pulses while the player aims.
            _views.Health.Show(_ball.RadiusPercent, _ball.Health);
        }

        private void ShowObstaclePoints(Obstacle obstacle)
        {
            _views.Score.ShowPoints(obstacle.transform.position, _score.PointsPerObstacle);
        }

        private void ShowCombo(BonusAward combo)
        {
            _views.Score.ShowCombo(combo.Center, combo.Tier.Multiplier, combo.Points);
            _audio.Play(ComboSounds.ForLevel(combo.Tier.Level));
        }
    }
}
