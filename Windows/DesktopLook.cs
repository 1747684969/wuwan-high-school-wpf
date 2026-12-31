using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.Windows
{
    internal sealed class DesktopLook
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Pixel { public int X,Y; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Pixel p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        readonly LookControl control = new LookControl();
        int cx, cy;

        public void Release(FrameworkElement owner)
        {
            if (!control.Sync(false,false,true)) return;
            owner.Cursor = null;
            if (owner.IsMouseCaptured) owner.ReleaseMouseCapture();
        }

        public void Read(FrameworkElement owner, Interface ui, bool frame, out double yaw, out double pitch)
        {
            yaw = pitch = 0;
            if (!ui.Active || !owner.IsLoaded || Window.GetWindow(owner)?.IsActive != true ||
                Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt) ||
                (!ui.FreeLook && (Mouse.LeftButton != MouseButtonState.Pressed || !owner.IsMouseOver)))
            {
                Release(owner);
                return;
            }
            if (!frame || owner.ActualWidth < 2 || owner.ActualHeight < 2) return;
            // PointToScreen converts WPF layout units to the same coordinates as GetCursorPos.
            Point center = owner.PointToScreen(new Point(owner.ActualWidth*.5,owner.ActualHeight*.5));
            int x = (int)Math.Round(center.X), y = (int)Math.Round(center.Y);
            if (control.Captured && (x != cx || y != cy || !owner.IsMouseCaptured)) Release(owner);
            if (control.Sync(true,true,false))
            {
                if (!owner.CaptureMouse()) { Release(owner); return; }
                owner.Cursor = Cursors.None;
                cx = x; cy = y;
            }
            if (!GetCursorPos(out Pixel pos)) { Release(owner); return; }
            control.Motion(pos.X-x,y-pos.Y);
            if ((pos.X != x || pos.Y != y) && !SetCursorPos(x,y)) { Release(owner); return; }
            control.Consume(ui.Sensitivity,out yaw,out pitch);
        }
    }
}
