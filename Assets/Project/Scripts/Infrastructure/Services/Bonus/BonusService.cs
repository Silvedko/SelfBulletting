using System;
using System.Collections.Generic;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Modes;

namespace SelfBulletting.Infrastructure.Services.Bonus
{
    /// <summary>
    /// Reads the bonuses from the config of the mode, so gameplay never looks into the configs for them itself.
    /// </summary>
    public sealed class BonusService : IBonusService
    {
        private readonly ModeConfigs _modes;

        public BonusService(ModeConfigs modes)
        {
            _modes = modes ?? throw new ArgumentNullException(nameof(modes));
        }

        public bool HasBonus(GameMode mode) => HasShotCombo(mode) || HasExtinguishBonus(mode);

        public bool HasShotCombo(GameMode mode) => GetCombo(mode).HasTiers;

        public BonusTier GetShotCombo(GameMode mode, int obstacles) => GetTier(GetCombo(mode).Tiers, obstacles);

        public bool HasExtinguishBonus(GameMode mode) => GetExtinguishBonus(mode).HasTiers;

        public float GetExtinguishWindowSeconds(GameMode mode) => GetExtinguishBonus(mode).WindowSeconds;

        public BonusTier GetExtinguishBonus(GameMode mode, int fires) => GetTier(GetExtinguishBonus(mode).Tiers, fires);

        private static BonusTier GetTier(IReadOnlyList<ComboTier> tiers, int count)
        {
            int level = ComboTiers.GetLevel(tiers, count);
            return level == 0 ? BonusTier.None : new BonusTier(ComboTiers.GetMultiplier(tiers, count), level);
        }

        private ComboSettings GetCombo(GameMode mode) => _modes.Get(mode).Combo;

        private ExtinguishBonusSettings GetExtinguishBonus(GameMode mode) => _modes.Get(mode).ExtinguishBonus;
    }
}
