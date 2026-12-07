using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Duo
{
    internal static class Presentation
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }
        delegate bool Visit(IntPtr window, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, IntPtr data);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flag);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetWindowLong(IntPtr window,int index);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder text,int size);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Rect rect);
        [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int Attribute(IntPtr window,int attribute,out Rect value,int size);
        [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int Attribute(IntPtr window,int attribute,out int value,int size);

        internal static bool IsFullScreen(Rectangle screen, IntPtr mascot)
        {
            bool covered = false;
            var className = new StringBuilder(128);
            EnumWindows(delegate(IntPtr window,IntPtr data) {
                if (window == mascot || !IsWindowVisible(window) || IsIconic(window) || GetAncestor(window,3) == mascot) return true;
                int cloaked;
                if (Attribute(window,14,out cloaked,4) == 0 && cloaked != 0) return true;
                Rect rect;
                if (Attribute(window,9,out rect,16) != 0 && !GetWindowRect(window,out rect)) return true;
                var bounds = Rectangle.FromLTRB(rect.Left,rect.Top,rect.Right,rect.Bottom);
                if (!bounds.Contains(screen.Left + screen.Width/2,screen.Top + screen.Height/2)) return true;
                GetClassName(window,className,className.Capacity);
                string name = className.ToString();
                if (name == "Progman" || name == "WorkerW" || name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd") return true;
                const int caption = 0x00C00000;
                bool maximizedWithTitle = IsZoomed(window) && (GetWindowLong(window,-16) & caption) == caption;
                bounds.Inflate(1,1);
                covered = bounds.Contains(screen) && !maximizedWithTitle;
                // Z order on this monitor matters even when focus is on the other screen.
                return !covered && (GetWindowLong(window,-20) & 0x80) != 0;
            },IntPtr.Zero);
            return covered;
        }
    }
}
