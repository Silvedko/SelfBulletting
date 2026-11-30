using System;
using UnityEngine;

namespace SelfBulletting.Configs
{
    /// <summary>
    /// Electric shields of a mode: indestructible boxes on the field, never on the ball's way to the door. A shot or a
    /// Hose drop that touches one is shocked: the ball loses <see cref="DamagePercent"/> per hit and the bonus or the
    /// combo running at that moment is lost. Where the shields stand depends only on the level, so a retry has the same.
    /// </summary>
    [Serializable]
    public sealed class ElectricShieldSettings
    {
        private const float DefaultPathReach = 1.5f;
        private const int DefaultVibrationMs = 60;
        private const float DefaultVibrationMinIntervalSeconds = 0.25f;

        [Tooltip("How many shields the round places. Fewer when the field has no room for all of them.")]
        [SerializeField, Min(0)] private int _count = 3;

        [Tooltip("What one hit takes from the ball, % of R0. In the Hose every drop is a hit, so keep it small there.")]
        [SerializeField, Range(0f, 100f)] private float _damagePercent = 5f;

        [Tooltip("Gap between a shield and the strip of the full-size ball along the path, meters.")]
        [SerializeField, Min(0f)] private float _pathClearance = 0.5f;

        [Tooltip("How much farther than the clearance a shield may stand from the path, meters: small = close to the path.")]
        [SerializeField, Min(0f)] private float _pathReach = DefaultPathReach;

        [Tooltip("No shield closer than this to the start or the finish, meters.")]
        [SerializeField, Min(0f)] private float _endClearRadius = 2.5f;

        [Tooltip("Gap between two shields, meters.")]
        [SerializeField, Min(0f)] private float _spacing = 1f;

        [Tooltip("Vibration pulse on a shock, milliseconds. 0 = no vibration.")]
        [SerializeField, Min(0)] private int _vibrationMs = DefaultVibrationMs;

        [Tooltip("No new shock pulse closer than this to the previous one, seconds: a Hose stream on a shield " +
            "buzzes in short pulses instead of one long hum.")]
        [SerializeField, Min(0f)] private float _vibrationMinIntervalSeconds = DefaultVibrationMinIntervalSeconds;

        public ElectricShieldSettings()
        {
        }

        public ElectricShieldSettings(int count, float damagePercent, float pathClearance, float endClearRadius,
            float spacing, int vibrationMs = DefaultVibrationMs,
            float vibrationMinIntervalSeconds = DefaultVibrationMinIntervalSeconds, float pathReach = DefaultPathReach)
        {
            _pathReach = pathReach;
            _count = count;
            _damagePercent = damagePercent;
            _pathClearance = pathClearance;
            _endClearRadius = endClearRadius;
            _spacing = spacing;
            _vibrationMs = vibrationMs;
            _vibrationMinIntervalSeconds = vibrationMinIntervalSeconds;
            Validate();
        }

        /// <summary>No shields: the mode plays without them.</summary>
        public static ElectricShieldSettings None { get; } = new ElectricShieldSettings(0, 0f, 0f, 0f, 0f);

        public int Count => _count;
        public float DamagePercent => _damagePercent;
        public float PathClearance => _pathClearance;
        public float PathReach => _pathReach;
        public float EndClearRadius => _endClearRadius;
        public float Spacing => _spacing;
        public int VibrationMs => _vibrationMs;
        public float VibrationMinIntervalSeconds => _vibrationMinIntervalSeconds;
        public bool HasShields => _count > 0;

        public void Validate()
        {
            _count = Mathf.Max(0, _count);
            _damagePercent = Mathf.Clamp(_damagePercent, 0f, 100f);
            _pathClearance = Mathf.Max(0f, _pathClearance);
            _pathReach = Mathf.Max(0f, _pathReach);
            _endClearRadius = Mathf.Max(0f, _endClearRadius);
            _spacing = Mathf.Max(0f, _spacing);
            _vibrationMs = Mathf.Max(0, _vibrationMs);
            _vibrationMinIntervalSeconds = Mathf.Max(0f, _vibrationMinIntervalSeconds);
        }
    }
}
