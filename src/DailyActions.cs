using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace Duo
{
    internal sealed class LocalSession
    {
        internal readonly bool Claude;
        internal readonly Guid Id;
        internal readonly DateTime Since, Until;
        internal readonly DateTime LastActivity, BusyUntil, PromptAt;
        internal readonly string Key, Project;
        internal string Provider { get { return Claude ? "Claude Code" : "Codex"; } }
        internal LocalSession(bool claude,string path,DateTime since,DateTime until,Guid recorded = default(Guid),bool conflicting = false,
            DateTime lastActivity = default(DateTime),DateTime busyUntil = default(DateTime),DateTime promptAt = default(DateTime),
            string project = null)
        {
            Claude = claude; Since = since; Until = until;
            string name = Path.GetFileNameWithoutExtension(path);
            if (!claude && name.StartsWith("rollout-",StringComparison.Ordinal) && name.Length >= 44)
                name = name.Substring(name.Length-36);
            Guid fileId;
            Guid.TryParseExact(name,"D",out fileId);
            if (!conflicting && (recorded == Guid.Empty || fileId == Guid.Empty || recorded == fileId))
                Id = recorded == Guid.Empty ? fileId : recorded;
            Key = Provider + "|" + (Id == Guid.Empty ? path : Id.ToString("D"));
            LastActivity = lastActivity == DateTime.MinValue ? since : lastActivity;
            BusyUntil = busyUntil; PromptAt = promptAt;
            Project = project;
        }
        internal PetActivity State(DateTime now)
        {
            if (Until > now) return PetActivity.Waiting;
            if (BusyUntil <= now) return PetActivity.Idle;
            return PromptAt <= now && (now-PromptAt).TotalSeconds < 4 ? PetActivity.Receiving : PetActivity.Working;
        }
        internal string Link(string claudeIndex)
        {
            if (Id == Guid.Empty) return null;
            if (!Claude) return "codex://threads/" + Id.ToString("D");
            if (!Directory.Exists(claudeIndex)) return null;
            string native = null;
            // The Desktop link uses its own local ID. Never substitute the CLI UUID into that link.
            foreach (var org in Directories(claudeIndex))
            foreach (var account in Directories(org))
            foreach (var file in Directory.EnumerateFiles(account,"local_*.json"))
            {
                var meta = new FileInfo(file);
                if ((meta.Attributes & FileAttributes.ReparsePoint) != 0 || meta.Length > 8*1024*1024) continue;
                string stem = Path.GetFileNameWithoutExtension(file);
                Guid guid;
                if (!Guid.TryParseExact(stem.Substring(6),"D",out guid)) continue;
                object record;
                try {
                    record = new JavaScriptSerializer { MaxJsonLength = 8*1024*1024 }.DeserializeObject(File.ReadAllText(file));
                } catch (ArgumentException) { continue; } catch (InvalidOperationException) { continue; }
                if (Fields.Get(record,"sessionId") as string != stem || Object.Equals(Fields.Get(record,"isArchived"),true) ||
                    !String.Equals(Fields.Get(record,"cliSessionId") as string,Id.ToString("D"),StringComparison.OrdinalIgnoreCase)) continue;
                if (native != null && native != stem) return null;
                native = stem;
            }
            return native == null ? null : "claude://claude.ai/epitaxy/" + native;
        }
        static IEnumerable<string> Directories(string parent)
        {
            foreach (var dir in Directory.EnumerateDirectories(parent))
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0) yield return dir;
        }
        delegate bool Visit(IntPtr hwnd,IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int command);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int length);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder title,int length);
        internal bool FocusIdentifiedTerminal()
        {
            if (Id == Guid.Empty) return false;
            string id = Id.ToString("D"); IntPtr match = IntPtr.Zero; int count = 0;
            var text = new StringBuilder(512);
            EnumWindows(delegate(IntPtr hwnd,IntPtr unused) {
                if (!IsWindowVisible(hwnd) || GetClassName(hwnd,text,text.Capacity) == 0) return true;
                string kind=text.ToString();
                if (kind != "ConsoleWindowClass" && kind != "CASCADIA_HOSTING_WINDOW_CLASS") return true;
                if (GetWindowText(hwnd,text,text.Capacity)>0 && text.ToString().IndexOf(id,StringComparison.OrdinalIgnoreCase)>=0)
                { match=hwnd; count++; }
                return count<2;
            },IntPtr.Zero);
            if (count!=1) return false;
            if (IsIconic(match)) ShowWindowAsync(match,9);
            return SetForegroundWindow(match);
        }
    }

    internal sealed class ActivityNotices
    {
        DateTime completed, shortEnd, weekEnd, capture, started;
        internal DateTime CelebrateUntil, RenewUntil;
        internal void Observe(Reading r,DateTime now)
        {
            if (r.Fault || r.Partial) return;
            bool initial = started == DateTime.MinValue;
            if (initial) started = now;
            if (r.CompletedAt > completed)
            {
                if (!initial && r.CompletedAt >= started && (now-r.CompletedAt).TotalSeconds <= 65)
                    CelebrateUntil = now.AddSeconds(4);
                completed = r.CompletedAt;
            }
            if (r.Captured <= capture || r.Captured > now) return;
            capture = r.Captured;
            bool renewed = Advance(ref shortEnd,r.Short,capture) | Advance(ref weekEnd,r.Week,capture);
            if (renewed) RenewUntil = now.AddSeconds(6);
        }
        static bool Advance(ref DateTime previous,Window fresh,DateTime seen)
        {
            if (fresh == null || fresh.End <= previous) return false;
            bool renewed = previous != DateTime.MinValue && seen >= previous;
            previous = fresh.End;
            return renewed;
        }
    }
}
