using System;

namespace HighSchoolSimulator.Core
{
    /// <summary>
    /// Data-driven school calendar. The game never hard-codes 1180 days.
    /// </summary>
    [Serializable]
    public sealed class AcademicCalendar
    {
        public DateTime AcademicYearStart { get; }
        public DateTime FirstGaokaoExam { get; }
        public DateTime SummerEnd { get; }

        public AcademicCalendar(DateTime academicYearStart, DateTime firstGaokaoExam, DateTime summerEnd)
        {
            if (firstGaokaoExam.Date <= academicYearStart.Date)
                throw new ArgumentException("The first Gaokao exam must occur after the academic year starts.", nameof(firstGaokaoExam));
            if (summerEnd.Date < firstGaokaoExam.Date)
                throw new ArgumentException("The summer end must not precede the first Gaokao exam.", nameof(summerEnd));

            AcademicYearStart = academicYearStart.Date;
            FirstGaokaoExam = firstGaokaoExam.Date;
            SummerEnd = summerEnd.Date;
        }

        public int DaysUntilGaokao(DateTime current)
        {
            var days = (FirstGaokaoExam - current.Date).Days;
            return Math.Max(0, days);
        }

        public bool IsBeforeGaokao(DateTime current) => current.Date < FirstGaokaoExam;

        public int SummerDay(DateTime current)
        {
            if (current.Date < FirstGaokaoExam)
                return 0;

            var day = (current.Date - FirstGaokaoExam).Days + 1;
            return Math.Min(day, (SummerEnd - FirstGaokaoExam).Days + 1);
        }
    }
}
