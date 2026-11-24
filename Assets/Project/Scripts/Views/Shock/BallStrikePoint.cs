using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>Where a bolt lands on the ball: the point of its surface that faces the shield.</summary>
    public static class BallStrikePoint
    {
        /// <param name="from">Where the bolt comes from.</param>
        public static Vector3 Get(Vector3 from, Vector3 ballCenter, float ballRadius)
        {
            Vector3 toSource = from - ballCenter;
            float distance = toSource.magnitude;

            // A source inside the ball has no side to face: the bolt lands on its top.
            if (distance <= ballRadius)
            {
                return ballCenter + Vector3.up * ballRadius;
            }

            return ballCenter + toSource * (ballRadius / distance);
        }
    }
}
