using System;
using SelfBulletting.Infrastructure.Services.Audio;
using SelfBulletting.Infrastructure.Services.Vibration;
using UnityEngine;

namespace SelfBulletting.Gameplay.Shields
{
    /// <summary>
    /// The crackle and the buzz of a shock. The sound is asked on every hit (the <see cref="SoundLibrary"/> limits its
    /// copies and their spacing); the phone vibrates at most once per <c>minIntervalSeconds</c>, so a Hose stream on a
    /// shield buzzes in short pulses instead of one long hum.
    /// </summary>
    public sealed class ShockFeedback
    {
        private readonly IAudioService _audio;
        private readonly IVibrationService _vibration;
        private readonly int _vibrationMs;
        private readonly float _minIntervalSeconds;
        private readonly Func<float> _clock;

        private bool _hasPulsed;
        private float _lastPulseTime;

        /// <param name="vibrationMs">Length of one pulse; 0 = no vibration.</param>
        /// <param name="minIntervalSeconds">No new pulse closer than this to the previous one.</param>
        /// <param name="clock">Time in seconds, e.g. <c>Time.unscaledTime</c>.</param>
        public ShockFeedback(IAudioService audio, IVibrationService vibration, int vibrationMs, float minIntervalSeconds,
            Func<float> clock)
        {
            _audio = audio;
            _vibration = vibration;
            _vibrationMs = Mathf.Max(0, vibrationMs);
            _minIntervalSeconds = Mathf.Max(0f, minIntervalSeconds);
            _clock = clock;
        }

        public void Play()
        {
            _audio.Play(SoundId.Shock);
            Vibrate();
        }

        private void Vibrate()
        {
            if (_vibrationMs == 0)
            {
                return;
            }

            float now = _clock();
            if (_hasPulsed && now - _lastPulseTime < _minIntervalSeconds)
            {
                return;
            }

            _hasPulsed = true;
            _lastPulseTime = now;
            _vibration.Pulse(_vibrationMs);
        }
    }
}
