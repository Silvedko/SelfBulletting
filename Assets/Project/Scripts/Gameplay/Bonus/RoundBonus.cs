using System;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Modes;
using SelfBulletting.Gameplay.Score;
using SelfBulletting.Infrastructure.Services.Bonus;
using UnityEngine;

namespace SelfBulletting.Gameplay.Bonus
{
    /// <summary>
    /// Every bonus of one round, and the only place bonus points come from. Classic, Slingshot and Arrow earn the combo
    /// of each shot; the Hose earns a bonus for fires put out together within the window (<see cref="ExtinguishBurst"/>).
    /// The tiers come from <see cref="IBonusService"/>; the bonus goes to the <see cref="ScoreCounter"/> as what the
    /// multiplier adds on top of the base points: obstacles × points per obstacle × (multiplier − 1). A hit on an
    /// electric shield interrupts the bonus in progress, which then pays nothing.
    /// </summary>
    public sealed class RoundBonus
    {
        private readonly IBonusService _bonus;
        private readonly GameMode _mode;
        private readonly ScoreCounter _score;
        private readonly ExtinguishBurst _burst;

        private bool _isShotInFlight;
        private bool _isShotInterrupted;

        public RoundBonus(IBonusService bonus, GameMode mode, ScoreCounter score)
        {
            _bonus = bonus ?? throw new ArgumentNullException(nameof(bonus));
            _mode = mode;
            _score = score ?? throw new ArgumentNullException(nameof(score));

            // A mode without the bonus never opens a burst.
            if (bonus.HasExtinguishBonus(mode))
            {
                _burst = new ExtinguishBurst(bonus.GetExtinguishWindowSeconds(mode));
            }
        }

        /// <summary>A shot was released: until <see cref="TryEndShot"/> a shield hit interrupts its combo.</summary>
        public void BeginShot()
        {
            _isShotInFlight = true;
            _isShotInterrupted = false;
        }

        /// <summary>The shot is resolved: pays its combo unless a shield hit interrupted it.</summary>
        /// <param name="impactPoint">Where the combo is shown.</param>
        /// <returns>True when the shot reached a combo tier and the combo was paid.</returns>
        public bool TryEndShot(int destroyedObstacles, Vector3 impactPoint, out BonusAward award)
        {
            if (destroyedObstacles < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(destroyedObstacles), destroyedObstacles,
                    "Cannot destroy a negative number of obstacles.");
            }

            bool isInterrupted = _isShotInterrupted;
            _isShotInFlight = false;
            _isShotInterrupted = false;

            if (isInterrupted)
            {
                award = default;
                return false;
            }

            return TryPay(_bonus.GetShotCombo(_mode, destroyedObstacles), destroyedObstacles, impactPoint, out award);
        }

        /// <summary>
        /// The Hose put a fire out at <paramref name="time"/>. Call <see cref="TryCloseBurst"/> with the same or a later
        /// time first, so a fire past the window never joins the burst it missed.
        /// </summary>
        public void AddFire(float time, Vector3 position)
        {
            _burst?.Add(time, position);
        }

        /// <summary>Closes the open burst once its window has passed and pays it.</summary>
        /// <returns>True when the closed burst reached a bonus tier and was paid.</returns>
        public bool TryCloseBurst(float time, out BonusAward award)
        {
            if (_burst != null && _burst.TryClose(time, out int fires, out Vector3 center))
            {
                return TryPay(_bonus.GetExtinguishBonus(_mode, fires), fires, center, out award);
            }

            award = default;
            return false;
        }

        /// <summary>Closes the open burst at once, window or not, and pays it: the turn is over.</summary>
        /// <returns>True when the closed burst reached a bonus tier and was paid.</returns>
        public bool TryCloseBurstNow(out BonusAward award)
        {
            if (_burst != null && _burst.TryCloseNow(out int fires, out Vector3 center))
            {
                return TryPay(_bonus.GetExtinguishBonus(_mode, fires), fires, center, out award);
            }

            award = default;
            return false;
        }

        /// <summary>
        /// An electric shield was hit: the bonus in progress pays nothing. The shot in flight loses its combo; the open
        /// burst is dropped and the next fire opens a new one. The obstacles keep their base points either way.
        /// </summary>
        /// <returns>True when a bonus was in progress.</returns>
        public bool Interrupt()
        {
            bool wasShotInProgress = _isShotInFlight && !_isShotInterrupted;
            _isShotInterrupted = _isShotInFlight;

            bool wasBurstOpen = _burst != null && _burst.Interrupt();
            return wasShotInProgress || wasBurstOpen;
        }

        private bool TryPay(BonusTier tier, int obstacles, Vector3 center, out BonusAward award)
        {
            if (!tier.IsReached)
            {
                award = default;
                return false;
            }

            int points = Mathf.RoundToInt(obstacles * _score.PointsPerObstacle *
                Mathf.Max(0f, tier.Multiplier - ComboTiers.NoMultiplier));
            _score.AddBonus(points);
            award = new BonusAward(center, obstacles, tier, points);
            return true;
        }
    }
}
