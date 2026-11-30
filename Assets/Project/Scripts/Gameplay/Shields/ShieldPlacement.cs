using System.Collections.Generic;
using SelfBulletting.Configs;
using SelfBulletting.Gameplay.Paths;
using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// Picks where the electric shields stand: inside the field, off the strip of the full-size ball along the path,
    /// away from the start, the finish and each other. The same seed gives the same spots, so a level always has the
    /// same shields. When the field has no room for all of them, fewer are placed.
    /// </summary>
    public sealed class ShieldPlacement
    {
        private const int AttemptsPerShield = 200;
        private const float FullTurnDegrees = 360f;
        private const float TangentStep = 0.1f;
        private const uint FnvOffset = 2166136261;
        private const uint FnvPrime = 16777619;

        private readonly Rect _field;
        private readonly GroundPath _path;
        private readonly ElectricShieldSettings _settings;
        private readonly float _ballRadius;
        private readonly float _footprintRadius;

        /// <param name="field">The field on the ground: x is the world X, y is the world Z.</param>
        /// <param name="ballRadius">R0, meters: the ball only shrinks, so its widest strip is kept clear.</param>
        /// <param name="footprintRadius">Circle on the ground that holds a shield at any turn, meters.</param>
        public ShieldPlacement(Rect field, GroundPath path, ElectricShieldSettings settings, float ballRadius,
            float footprintRadius)
        {
            _field = field;
            _path = path;
            _settings = settings;
            _ballRadius = ballRadius;
            _footprintRadius = Mathf.Max(0f, footprintRadius);
        }

        /// <summary>A seed that stays the same between runs and platforms, unlike string.GetHashCode.</summary>
        public static int GetSeed(string levelName)
        {
            uint hash = FnvOffset;
            foreach (char symbol in levelName ?? string.Empty)
            {
                hash = (hash ^ symbol) * FnvPrime;
            }

            return unchecked((int)hash);
        }

        /// <param name="results">Filled with the ground pose of every shield, at the height of the path start.</param>
        /// <returns>How many shields found a spot.</returns>
        public int Place(int seed, List<Pose> results)
        {
            results.Clear();
            var random = new System.Random(seed);
            float groundHeight = _path.Start.y;

            for (int shield = 0; shield < _settings.Count; shield++)
            {
                for (int attempt = 0; attempt < AttemptsPerShield; attempt++)
                {
                    Vector3 position = PickNearPath(random, groundHeight);
                    float yaw = (float)random.NextDouble() * FullTurnDegrees;

                    if (IsFree(position, results))
                    {
                        results.Add(new Pose(position, Quaternion.Euler(0f, yaw, 0f)));
                        break;
                    }
                }
            }

            return results.Count;
        }

        /// <summary>A spot beside the path: the nearest it may stand plus up to PathReach more, on a random side.</summary>
        private Vector3 PickNearPath(System.Random random, float groundHeight)
        {
            float distance = (float)random.NextDouble() * _path.Length;
            Vector3 center = _path.GetPoint(distance);
            Vector3 ahead = _path.GetPoint(distance + TangentStep) - _path.GetPoint(distance - TangentStep);
            var tangent = new Vector2(ahead.x, ahead.z);
            tangent = tangent.sqrMagnitude > Mathf.Epsilon ? tangent.normalized : Vector2.up;

            float nearest = _ballRadius + _settings.PathClearance + _footprintRadius;
            float offset = nearest + (float)random.NextDouble() * _settings.PathReach;
            float side = random.NextDouble() < 0.5 ? -1f : 1f;
            var normal = new Vector2(-tangent.y, tangent.x) * (side * offset);
            return new Vector3(center.x + normal.x, groundHeight, center.z + normal.y);
        }

        private bool IsFree(Vector3 position, List<Pose> placed)
        {
            if (!IsInsideField(position))
            {
                return false;
            }

            if (_path.FlatDistanceTo(position) < _ballRadius + _settings.PathClearance + _footprintRadius)
            {
                return false;
            }

            float endClearance = _settings.EndClearRadius + _footprintRadius;
            if (FlatDistance(position, _path.Start) < endClearance || FlatDistance(position, _path.Finish) < endClearance)
            {
                return false;
            }

            float shieldClearance = _footprintRadius * 2f + _settings.Spacing;
            foreach (Pose other in placed)
            {
                if (FlatDistance(position, other.position) < shieldClearance)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsInsideField(Vector3 position) =>
            position.x - _footprintRadius >= _field.xMin && position.x + _footprintRadius <= _field.xMax &&
            position.z - _footprintRadius >= _field.yMin && position.z + _footprintRadius <= _field.yMax;

        private static float Lerp(float min, float max, System.Random random) =>
            Mathf.Lerp(min, max, (float)random.NextDouble());

        private static float FlatDistance(Vector3 left, Vector3 right) =>
            new Vector2(left.x - right.x, left.z - right.z).magnitude;
    }
}
