using System;

namespace HighSchoolSimulator.Core
{
    public enum ClockMode
    {
        RealTime,
        FastForward,
        Sleep
    }

    /// <summary>
    /// Game-local clock. It is independent from the player's operating-system time.
    /// </summary>
    public sealed class GameClock
    {
        public DateTime Current { get; private set; }
        public ClockMode Mode { get; private set; }
        public double MinutesPerRealSecond { get; private set; }

        public event Action<DateTime> Advanced;

        public GameClock(DateTime start)
        {
            Current = start;
            Mode = ClockMode.RealTime;
            MinutesPerRealSecond = 1d;
        }

        public void SetMode(ClockMode mode, double minutesPerRealSecond)
        {
            if (!(minutesPerRealSecond > 0d) || double.IsInfinity(minutesPerRealSecond))
                throw new ArgumentOutOfRangeException(nameof(minutesPerRealSecond));

            Mode = mode;
            MinutesPerRealSecond = minutesPerRealSecond;
        }

        public void AdvanceMinutes(int minutes)
        {
            if (minutes < 0)
                throw new ArgumentOutOfRangeException(nameof(minutes));
            if (minutes == 0)
                return;

            Current = Current.AddMinutes(minutes);
            Advanced?.Invoke(Current);
        }

        public void AdvanceTo(DateTime target)
        {
            if (target < Current)
                throw new ArgumentException("The game clock cannot move backwards.", nameof(target));

            if ((target - Current).Ticks % TimeSpan.TicksPerMinute != 0) throw new ArgumentException("Expected a whole minute.", nameof(target));
            AdvanceMinutes(checked((int)(target - Current).TotalMinutes));
        }
    }
}
