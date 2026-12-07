using System;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace Duo
{
    internal static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        internal static void Main()
        {
            string id = @"Local\DUO-Alien-Code-" + WindowsIdentity.GetCurrent().User.Value;
            bool first;
            using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + "-show"))
            using (var single = new Mutex(true, id, out first))
            {
                if (!first) { show.Set(); return; }
                try
                {
                    SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var pet = new Desktop(Preferences.Load(), Feed.Default(true), Feed.Default(false)))
                    {
                        var handle = pet.Handle;
                        var listener = ThreadPool.RegisterWaitForSingleObject(show, delegate {
                            try { pet.BeginInvoke(new Action(pet.Reveal)); }
                            catch (InvalidOperationException) { /* The window is closing. */ }
                        }, null, Timeout.Infinite, false);
                        try { Application.Run(pet); } finally { listener.Unregister(null); }
                    }
                }
                finally { single.ReleaseMutex(); }
            }
        }
    }
}
