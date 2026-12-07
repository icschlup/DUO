using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace Duo
{
    internal static class PreviewDesktop
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")]
        static extern bool CloseDesktop(IntPtr desktop);

        internal static void Run(Action preview)
        {
            // Read/write desktop objects and create windows and menus. Never switch the input desktop.
            const uint access = 0x0001 | 0x0002 | 0x0004 | 0x0080;
            IntPtr desk = CreateDesktop("DUO-preview-" + Guid.NewGuid().ToString("N"),
                IntPtr.Zero, IntPtr.Zero, 0, access, IntPtr.Zero);
            if (desk == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                Exception failure = null;
                var worker = new Thread(new ThreadStart(delegate {
                    try
                    {
                        if (!SetThreadDesktop(desk)) throw new Win32Exception(Marshal.GetLastWin32Error());
                        preview();
                    }
                    catch (Exception e) { failure = e; }
                }));
                worker.SetApartmentState(ApartmentState.STA);
                worker.Start();
                worker.Join();
                if (failure != null) throw new InvalidOperationException("Preview: " + failure.Message, failure);
            }
            finally { CloseDesktop(desk); }
        }
    }
}
