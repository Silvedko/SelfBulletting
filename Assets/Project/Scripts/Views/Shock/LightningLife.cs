using UnityEngine;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// The life of one bolt: it strikes at full brightness, changes its shape every few frames and fades out.
    /// The brightness also jumps a little on every new shape, so the bolt flickers as it fades.
    /// </summary>
    public sealed class LightningLife
    {
        private readonly float _durationSeconds;
        private readonly float _reshapeSeconds;
        private readonly float _flickerDip;

        private float _age;
        private float _sinceReshape;
        private int _shapes;

        /// <param name="durationSeconds">From the strike to dark.</param>
        /// <param name="reshapeSeconds">How often the bolt gets a new shape.</param>
        /// <param name="flickerDip">Every other shape is this much dimmer, 0..1.</param>
        public LightningLife(float durationSeconds, float reshapeSeconds, float flickerDip)
        {
            _durationSeconds = Mathf.Max(Mathf.Epsilon, durationSeconds);
            _reshapeSeconds = Mathf.Max(Mathf.Epsilon, reshapeSeconds);
            _flickerDip = Mathf.Clamp01(flickerDip);
            _age = _durationSeconds;
        }

        public bool IsAlive => _age < _durationSeconds;

        /// <summary>0..1: 1 at the strike, 0 once the bolt is gone.</summary>
        public float Intensity
        {
            get
            {
                if (!IsAlive)
                {
                    return 0f;
                }

                float fade = 1f - _age / _durationSeconds;
                float flicker = _shapes % 2 == 0 ? 1f : 1f - _flickerDip;
                return fade * flicker;
            }
        }

        /// <summary>A new strike: full brightness, and the first shape is due now.</summary>
        public void Start()
        {
            _age = 0f;
            _sinceReshape = 0f;
            _shapes = 0;
        }

        public void Stop()
        {
            _age = _durationSeconds;
        }

        /// <returns>True when the bolt needs a new shape this frame.</returns>
        public bool Tick(float deltaTime)
        {
            if (!IsAlive)
            {
                return false;
            }

            _age += deltaTime;
            _sinceReshape += deltaTime;
            if (!IsAlive || _sinceReshape < _reshapeSeconds)
            {
                return false;
            }

            _sinceReshape %= _reshapeSeconds;
            _shapes++;
            return true;
        }
    }
}
