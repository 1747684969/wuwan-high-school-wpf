using System;

namespace HighSchoolSimulator.Core
{
    // A game minute is the smallest lighting step. No wall-clock time or gameplay RNG.
    public readonly struct Daylight
    {
        public readonly double Elevation, Azimuth, Sun, Shadow, Clouds, Lamps, Day, Gold;
        public readonly bool Indoor;
        public Daylight(int minute, string weather, bool room)
        {
            Indoor = room;
            double hours = Math.Min(1440, Math.Max(0, minute)) / 60.0;
            Clouds = weather == "雷雨" ? .88 : weather == "阵雨" ? .72 :
                     weather == "多云" ? .46 : weather == "晴间多云" ? .17 : 0;
            double arc = Math.Sin(Math.PI * (hours - 6.1) / 12.4);
            Day = Smooth(-.09,.17,arc);
            Gold = (1 - Smooth(.12,.59,arc)) * Day * (1 - Clouds);
            Elevation = Math.Max(6, 66 * arc);
            Azimuth = (hours - 12.3) * 12.6;
            Sun = room ? 0 : (.24 + .95 * Math.Sqrt(Math.Max(0,arc))) * Day * (1 - .83 * Clouds);
            Shadow = room ? 0 : (.83 - .55 * Clouds) * Day;
            Lamps = room ? 1 : Math.Max(1 - Smooth(-.01,.26,arc), Clouds * .38);
        }
        static double Smooth(double from, double to, double value)
        {
            double t = Math.Max(0, Math.Min(1,(value - from) / (to - from)));
            return t * t * (3 - 2 * t);
        }
    }
}
