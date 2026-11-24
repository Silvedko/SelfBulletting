using System;

namespace SelfBulletting.Views.Shock
{
    /// <summary>
    /// A fixed number of slots for effects made before the round. A free slot is handed out first; when every slot is
    /// busy, the one taken longest ago is taken again, so a burst of hits never creates anything and the newest hit
    /// always shows.
    /// </summary>
    public sealed class SlotPool
    {
        private const long Free = -1;

        private readonly long[] _takenAt;
        private long _takes;

        public SlotPool(int size)
        {
            if (size < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(size), size, "A pool needs at least one slot.");
            }

            _takenAt = new long[size];
            for (int i = 0; i < size; i++)
            {
                _takenAt[i] = Free;
            }
        }

        public int Size => _takenAt.Length;

        public int BusyCount
        {
            get
            {
                int count = 0;
                foreach (long takenAt in _takenAt)
                {
                    if (takenAt != Free)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsBusy(int slot) => _takenAt[slot] != Free;

        /// <returns>The first free slot, or the oldest busy one when none is free.</returns>
        public int Take()
        {
            int chosen = 0;
            for (int i = 0; i < _takenAt.Length; i++)
            {
                if (_takenAt[i] == Free)
                {
                    chosen = i;
                    break;
                }

                if (_takenAt[i] < _takenAt[chosen])
                {
                    chosen = i;
                }
            }

            _takenAt[chosen] = _takes++;
            return chosen;
        }

        public void Release(int slot)
        {
            _takenAt[slot] = Free;
        }
    }
}
