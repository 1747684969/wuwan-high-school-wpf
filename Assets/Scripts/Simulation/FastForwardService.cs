using System;

namespace HighSchoolSimulator.Core
{
    public sealed class FastForwardService
    {
        private readonly GameClock _clock;

        public FastForwardService(GameClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        public void AdvanceUntil(DateTime target, Func<DateTime, bool> shouldInterrupt)
        {
            if (target < _clock.Current)
                throw new ArgumentException("The target must be after the current time.", nameof(target));
            if (shouldInterrupt == null)
                throw new ArgumentNullException(nameof(shouldInterrupt));

            if ((target - _clock.Current).Ticks % TimeSpan.TicksPerMinute != 0)
                throw new ArgumentException("Expected a whole minute.", nameof(target));
            var mode = _clock.Mode;
            var speed = _clock.MinutesPerRealSecond;
            try
            {
                _clock.SetMode(ClockMode.FastForward, 30d);
                while (_clock.Current < target)
                {
                    _clock.AdvanceMinutes(1);
                    if (shouldInterrupt(_clock.Current)) break;
                }
            }
            finally { _clock.SetMode(mode, speed); }
        }
    }
}
