namespace SelfBulletting.Gameplay.Presentation
{
    /// <summary>
    /// Look of one electric shield. Lives on the shield prefab next to <see cref="Shields.ElectricShield"/>.
    /// </summary>
    public interface IElectricShieldView
    {
        /// <summary>A shot or a drop touched the shield and the ball was shocked.</summary>
        void PlayShock();
    }
}
