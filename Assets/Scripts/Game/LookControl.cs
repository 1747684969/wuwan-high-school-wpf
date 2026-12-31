using System;

namespace HighSchoolSimulator.Core
{
    // Engines own the OS cursor. This class never holds input across a menu or focus change.
    public sealed class LookControl
    {
        public bool Captured { get; private set; }
        private double dx, dy;
        private bool ignoreMotion;

        public bool Sync(bool active, bool focused, bool release)
        {
            bool next = active && focused && !release;
            if (Captured == next) return false;
            Captured = next;
            dx = dy = 0;
            ignoreMotion = next;  // lock/warp and the click that closed the UI
            return true;
        }

        public void Motion(double right, double up)
        {
            if (!Captured || ignoreMotion || double.IsNaN(right) || double.IsNaN(up)) return;
            dx += right;
            dy += up;
        }
        public void Consume(int sensitivity, out double yaw, out double pitch)
        {
            double scale = Math.Max(1,Math.Min(5,sensitivity)) * .045;
            yaw = Math.Max(-100, Math.Min(100, dx * scale));
            pitch = Math.Max(-85, Math.Min(85, dy * scale));
            dx = dy = 0;
            ignoreMotion = false;
        }
    }
}
