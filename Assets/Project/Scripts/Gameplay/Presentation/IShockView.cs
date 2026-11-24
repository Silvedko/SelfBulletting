using UnityEngine;

namespace SelfBulletting.Gameplay.Presentation
{
    /// <summary>
    /// The electric shock between a shield and the player ball: a bolt of lightning on every hit. Shocks come fast in
    /// the Hose (one per drop), so a view keeps a fixed number of bolts made before the round and reuses them.
    /// </summary>
    public interface IShockView
    {
        /// <param name="from">The point on the shield the bolt leaves from.</param>
        /// <param name="ballCenter">Centre of the player ball after the hit.</param>
        /// <param name="ballRadius">Radius of the player ball after the hit, meters: the bolt ends on its surface.</param>
        void PlayShock(Vector3 from, Vector3 ballCenter, float ballRadius);
    }
}
