using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;

namespace Duo
{
    internal static class DesktopSmoke
    {
        [StructLayout(LayoutKind.Sequential)]
        struct JobAccounting
        {
            public long User, Kernel, PeriodUser, PeriodKernel;
            public uint Faults, TotalProcesses, ActiveProcesses, Terminated;
        }
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern IntPtr CreateJobObject(IntPtr options, string name);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll")] static extern bool QueryInformationJobObject(IntPtr job, int type, out JobAccounting info, int size, IntPtr returned);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        delegate bool EnumCallback(IntPtr window, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback callback, IntPtr data);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window, System.Text.StringBuilder text, int size);
        static IntPtr WindowFor(int pid)
        {
            IntPtr result = IntPtr.Zero;
            EnumWindows(delegate(IntPtr w, IntPtr data) {
                uint owner; GetWindowThreadProcessId(w,out owner);
                if (owner != pid) return true;
                var name = new System.Text.StringBuilder(128); GetWindowText(w,name,128);
                if (name.ToString() != "DUO" && !name.ToString().StartsWith("DUO — ",StringComparison.Ordinal)) return true;
                result = w; return false;
            }, IntPtr.Zero);
            return result;
        }
        internal static void Run(string dir)
        {
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DUO.exe");
            string name = @"Local\DUO-Alien-Code-" + WindowsIdentity.GetCurrent().User.Value;
            Mutex previous;
            if (Mutex.TryOpenExisting(name,out previous)) { previous.Dispose(); throw new Exception("Feche a instância aberta para testar o executável isoladamente."); }
            using (var reader = new BinaryReader(File.OpenRead(exe)))
            {
                reader.BaseStream.Position = 0x3c;
                reader.BaseStream.Position = reader.ReadInt32() + 24 + 68;
                if (reader.ReadUInt16() != 2) throw new Exception("Subsistema gráfico incorreto.");
            }
            var start = new ProcessStartInfo(exe) { UseShellExecute = false };
            start.EnvironmentVariables["CLAUDE_CONFIG_DIR"] = dir;
            start.EnvironmentVariables["CODEX_HOME"] = dir;
            var job = CreateJobObject(IntPtr.Zero,null);
            if (job == IntPtr.Zero) throw new Exception("Contador de processos indisponível.");
            try
            {
                using (var first = Process.Start(start))
                {
                    try
                    {
                        if (!AssignProcessToJobObject(job,first.Handle)) throw new Exception("Falha ao associar contador.");
                        first.WaitForInputIdle(8000);
                        for (int i = 0; i < 80 && WindowFor(first.Id) == IntPtr.Zero; i++) Thread.Sleep(100);
                        if (WindowFor(first.Id) == IntPtr.Zero) throw new Exception("Janela principal ausente.");
                        using (var second = Process.Start(start))
                        {
                            if (!second.WaitForExit(5000))
                            { second.Kill(); second.WaitForExit(); throw new Exception("Segunda instância persistiu."); }
                            if (second.ExitCode != 0) throw new Exception("Segunda abertura falhou.");
                        }
                        // The fixture has recent usage, so the visible HUD polls every two seconds.
                        Thread.Sleep(11000);
                        JobAccounting info;
                        if (!QueryInformationJobObject(job,1,out info,Marshal.SizeOf(typeof(JobAccounting)),IntPtr.Zero) ||
                            info.TotalProcesses != 1 || info.ActiveProcesses != 1 || WindowFor(first.Id) == IntPtr.Zero)
                            throw new Exception("Processo filho ou encerramento inesperado.");
                        if (!PostMessage(WindowFor(first.Id),0x10,IntPtr.Zero,IntPtr.Zero) || !first.WaitForExit(5000) || first.ExitCode != 0)
                            throw new Exception("Encerramento inesperado.");
                        Console.WriteLine("Desktop real: PE gráfico, janela aberta, segunda abertura concluída, zero filhos no intervalo de 11 s, saída normal.");
                    }
                    finally { if (!first.HasExited) { first.Kill(); first.WaitForExit(); } }
                }
            }
            finally { CloseHandle(job); }
        }
    }
}
