using SelfBulletting.Gameplay.Modes;

namespace SelfBulletting.Infrastructure.Services.Bonus
{
    /// <summary>
    /// Bonuses of every game mode, read from the mode's config: the combo of a shot and the bonus for fires put out
    /// together. A mode without a bonus answers with no tiers reached. The service keeps no state: the bonus in progress
    /// during a round lives in the round's own tracker (<c>RoundBonus</c>), which asks the service for the tiers.
    /// </summary>
    public interface IBonusService
    {
        /// <summary>The mode pays any bonus at all, so the final screen keeps the combo line.</summary>
        bool HasBonus(GameMode mode);

        /// <summary>The mode pays a combo for obstacles one shot destroys.</summary>
        bool HasShotCombo(GameMode mode);

        /// <summary>The combo tier a shot that destroys <paramref name="obstacles"/> obstacles reaches in the mode.</summary>
        BonusTier GetShotCombo(GameMode mode, int obstacles);

        /// <summary>The mode pays a bonus for fires put out together.</summary>
        bool HasExtinguishBonus(GameMode mode);

        /// <summary>Fires that go out within this many seconds of the first one count as put out together.</summary>
        float GetExtinguishWindowSeconds(GameMode mode);

        /// <summary>The bonus tier <paramref name="fires"/> fires put out together reach in the mode.</summary>
        BonusTier GetExtinguishBonus(GameMode mode, int fires);
    }
}
