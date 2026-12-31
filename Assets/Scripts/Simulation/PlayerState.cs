using System;

namespace HighSchoolSimulator.Core
{
    [Serializable]
    public sealed class PlayerState
    {
        public double Energy { get; private set; } = 75d;
        public double Focus { get; private set; } = 70d;
        public double Stress { get; private set; } = 20d;
        public double SleepDebtHours { get; private set; }

        public PlayerState() { }
        public PlayerState(PlayerSnapshot s)
        {
            Energy=s.Energy; Focus=s.Focus; Stress=s.Stress; SleepDebtHours=s.SleepDebtHours;
        }
        public PlayerSnapshot Snapshot() => new PlayerSnapshot { Energy=Energy, Focus=Focus, Stress=Stress, SleepDebtHours=SleepDebtHours };
        public void ApplySleep(double hours, double routineFactor, double familyStress)
        {
            if (hours < 0d || hours > 24d)
                throw new ArgumentOutOfRangeException(nameof(hours));
            if (routineFactor < 0d || routineFactor > 1d)
                throw new ArgumentOutOfRangeException(nameof(routineFactor));
            if (familyStress < 0d || familyStress > 100d)
                throw new ArgumentOutOfRangeException(nameof(familyStress));

            var sleepQuality = Clamp((hours / 8d) * routineFactor - familyStress / 250d, 0d, 1d);
            var shortage = Math.Max(0d, 8d - hours);
            var recovery = Math.Min(SleepDebtHours, Math.Max(0d, hours - 7d) * 0.5d);

            SleepDebtHours = Clamp(SleepDebtHours + shortage - recovery, 0d, 24d);
            Energy = Clamp(Energy + sleepQuality * 25d - (1d - sleepQuality) * 8d, 0d, 100d);
            Focus = Clamp(Focus + sleepQuality * 20d - SleepDebtHours * 1.5d, 0d, 100d);
            Stress = Clamp(Stress - sleepQuality * 10d + SleepDebtHours * 0.75d, 0d, 100d);
        }

        public void ApplySchoolDay(double studyHours, double socialSupport)
        {
            if (studyHours < 0d || studyHours > 24d)
                throw new ArgumentOutOfRangeException(nameof(studyHours));
            if (socialSupport < 0d || socialSupport > 100d)
                throw new ArgumentOutOfRangeException(nameof(socialSupport));

            Energy = Clamp(Energy - studyHours * 2.5d, 0d, 100d);
            Focus = Clamp(Focus - studyHours * 0.5d + socialSupport * 0.05d, 0d, 100d);
            Stress = Clamp(Stress + studyHours * 1.2d - socialSupport * 0.08d, 0d, 100d);
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
