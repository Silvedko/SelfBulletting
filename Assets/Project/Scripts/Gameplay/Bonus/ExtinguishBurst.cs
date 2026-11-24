using UnityEngine;

namespace SelfBulletting.Gameplay.Bonus
{
    /// <summary>
    /// Groups the fires the Hose puts out into bursts by time: the first fire opens a burst, and every fire that goes out
    /// within the window of that first one joins it. Once the window has passed the burst closes. Only groups: what a
    /// burst earns is up to <see cref="RoundBonus"/>.
    /// </summary>
    public sealed class ExtinguishBurst
    {
        private readonly float _windowSeconds;

        private bool _isOpen;
        private float _openedAt;
        private int _fires;
        private Vector3 _positionSum;

        public ExtinguishBurst(float windowSeconds)
        {
            _windowSeconds = windowSeconds;
        }

        /// <summary>
        /// A fire went out at <paramref name="time"/>. Call <see cref="TryClose"/> with the same or a later time first,
        /// so a fire past the window never joins the burst it missed.
        /// </summary>
        public void Add(float time, Vector3 position)
        {
            if (!_isOpen)
            {
                _isOpen = true;
                _openedAt = time;
                _fires = 0;
                _positionSum = Vector3.zero;
            }

            _fires++;
            _positionSum += position;
        }

        /// <summary>Closes the open burst once its window has passed.</summary>
        /// <param name="fires">How many fires went out together.</param>
        /// <param name="center">The middle of those fires.</param>
        /// <returns>True when a burst closed.</returns>
        public bool TryClose(float time, out int fires, out Vector3 center)
        {
            if (_isOpen && time - _openedAt >= _windowSeconds)
            {
                return Close(out fires, out center);
            }

            fires = 0;
            center = default;
            return false;
        }

        /// <summary>Closes the open burst at once, window or not: the turn is over.</summary>
        /// <returns>True when a burst closed.</returns>
        public bool TryCloseNow(out int fires, out Vector3 center)
        {
            if (_isOpen)
            {
                return Close(out fires, out center);
            }

            fires = 0;
            center = default;
            return false;
        }

        /// <summary>Drops the open burst without closing it; the next fire opens a new one.</summary>
        /// <returns>True when a burst was open.</returns>
        public bool Interrupt()
        {
            bool wasOpen = _isOpen;
            _isOpen = false;
            return wasOpen;
        }

        private bool Close(out int fires, out Vector3 center)
        {
            _isOpen = false;
            fires = _fires;
            center = _positionSum / _fires;
            return true;
        }
    }
}
