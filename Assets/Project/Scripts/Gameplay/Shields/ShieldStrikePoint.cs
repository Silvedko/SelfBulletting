using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// Where the bolt of a shock leaves the shield: the point of the top face of its box nearest to the target, so the
    /// lightning jumps from the upper edge that faces the ball. Works in the local space of the box.
    /// </summary>
    public static class ShieldStrikePoint
    {
        private const float Half = 0.5f;

        /// <param name="localTarget">The target in the local space of the box (e.g. the ball centre).</param>
        /// <param name="boxCenter">Centre of the box, local space.</param>
        /// <param name="boxSize">Size of the box, local space.</param>
        /// <returns>The point on the top face, local space.</returns>
        public static Vector3 OnTop(Vector3 localTarget, Vector3 boxCenter, Vector3 boxSize)
        {
            Vector3 halfSize = Abs(boxSize) * Half;
            return new Vector3(
                Mathf.Clamp(localTarget.x, boxCenter.x - halfSize.x, boxCenter.x + halfSize.x),
                boxCenter.y + halfSize.y,
                Mathf.Clamp(localTarget.z, boxCenter.z - halfSize.z, boxCenter.z + halfSize.z));
        }

        private static Vector3 Abs(Vector3 vector) => new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));
    }
}
