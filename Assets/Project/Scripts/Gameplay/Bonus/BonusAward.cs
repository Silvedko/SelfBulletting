using SelfBulletting.Infrastructure.Services.Bonus;
using UnityEngine;

namespace SelfBulletting.Gameplay.Bonus
{
    /// <summary>A bonus paid: where to show it, how many obstacles earned it, the tier they reached and the points.</summary>
    public readonly struct BonusAward
    {
        public BonusAward(Vector3 center, int obstacles, BonusTier tier, int points)
        {
            Center = center;
            Obstacles = obstacles;
            Tier = tier;
            Points = points;
        }

        /// <summary>The impact point of the shot, or the middle of the fires put out together.</summary>
        public Vector3 Center { get; }

        public int Obstacles { get; }
        public BonusTier Tier { get; }

        /// <summary>What the multiplier adds on top of the base points of the obstacles.</summary>
        public int Points { get; }
    }
}
