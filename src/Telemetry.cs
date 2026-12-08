using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Duo
{
    internal static class Fields
    {
        internal static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        internal static object Get(object record, string key)
        {
            var map = record as Dictionary<string, object>;
            object value;
            return map != null && map.TryGetValue(key, out value) ? value : null;
        }
        internal static long? Count(object record, string key)
        {
            object v = Get(record, key);
            if (!(v is int || v is long)) return null;
            long n = Convert.ToInt64(v);
            return n >= 0 && n <= 1000000000000000L ? (long?)n : null;
        }
        internal static DateTime Time(object record)
        {
            DateTimeOffset value;
            return DateTimeOffset.TryParse(Get(record, "timestamp") as string, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out value) ? value.UtcDateTime : DateTime.MinValue;
        }
    }

    internal sealed class Window
    {
        internal double Used;
        internal DateTime End;
        internal static Window Parse(object data, string percentKey)
        {
            object pct = Fields.Get(data, percentKey);
            long? end = Fields.Count(data, "resets_at");
            if (!(pct is int || pct is long || pct is double || pct is decimal) ||
                !end.HasValue || end > 253402300799L) return null;
            double n = Convert.ToDouble(pct);
            return n >= 0 && n <= 100 ? new Window { Used = n, End = Fields.Epoch.AddSeconds(end.Value) } : null;
        }
        internal static Window Fresh(Window w, DateTime captured, DateTime now)
        {
            return w != null && captured <= now && now - captured <= TimeSpan.FromMinutes(10) && now < w.End ? w : null;
        }
    }

    internal enum PetActivity { Idle, Working, Receiving, Waiting }

    internal sealed class Reading
    {
        internal long? Tokens;
        internal DateTime Activity, Captured, PromptAt, BusyUntil, WaitingUntil;
        internal DateTime CompletedAt;
        internal readonly List<LocalSession> Sessions = new List<LocalSession>();
        internal Window Short, Week;
        internal bool Partial, Missing, Fault;
        internal bool RecentUsage(DateTime now) { return Activity != DateTime.MinValue && now >= Activity && now - Activity < TimeSpan.FromSeconds(90); }
        internal bool Working(DateTime now) { return now < BusyUntil; }
        internal PetActivity State(DateTime now)
        {
            if (now < WaitingUntil) return PetActivity.Waiting;
            if (PromptAt != DateTime.MinValue && now >= PromptAt && now - PromptAt < TimeSpan.FromSeconds(4))
                return PetActivity.Receiving;
            return Working(now) ? PetActivity.Working : PetActivity.Idle;
        }
        internal bool Alert { get { return (Short != null && Short.Used >= 85) || (Week != null && Week.Used >= 85); } }
    }

    internal sealed class Entry
    {
        internal DateTime Time;
        internal long Tokens;
    }

    internal sealed class Cursor
    {
        internal long Offset, ObservedSize = -1;
        internal DateTime Write, Created, TokenTime, LimitTime;
        internal bool Drop, Pending;
        internal long? Tokens;
        internal Window Short, Week;
        internal DateTime SignalAt, PromptAt, BusyUntil;
        internal DateTime CompletedAt;
        internal string TurnId;
        internal Guid SessionId;
        internal string Project;
        internal bool ConflictingSession;
        internal readonly Dictionary<string, DateTime> Requests = new Dictionary<string, DateTime>();
        internal readonly MemoryStream Line = new MemoryStream();
        internal readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();
    }

    internal sealed class Feed
    {
        const int Chunk = 1024 * 1024, MaxLine = 2 * Chunk;
        readonly bool claude;
        readonly string root, statusFile;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = MaxLine, RecursionLimit = 128 };
        readonly Dictionary<string, Cursor> files = new Dictionary<string, Cursor>(StringComparer.OrdinalIgnoreCase);
        readonly byte[] buffer = new byte[65536];
        DateTime nextDiscovery;
        DateTime statusWrite, statusCapture;
        long statusSize = -1;
        Window statusShort, statusWeek;
        int rotation;
        int changed, inventoryChanged;
        bool missing, discoveryFault;
        internal long BytesRead;
        internal bool HasChanges { get { return Volatile.Read(ref changed) != 0; } }
        internal FileSystemWatcher Watch()
        {
            if (!Directory.Exists(root)) return null;
            FileSystemWatcher watcher = null;
            try
            {
                watcher = new FileSystemWatcher(root,"*.jsonl") { IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size };
                watcher.Changed += delegate { Interlocked.Exchange(ref changed,1); };
                FileSystemEventHandler inventory = delegate { MarkInventory(); };
                watcher.Created += inventory; watcher.Deleted += inventory;
                watcher.Renamed += delegate { MarkInventory(); };
                watcher.Error += delegate { MarkInventory(); };
                watcher.EnableRaisingEvents = true;
                return watcher;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (System.ComponentModel.Win32Exception) { }
            if (watcher != null) watcher.Dispose();
            return null; // Periodic discovery and polling remain available.
        }
        void MarkInventory()
        {
            Interlocked.Exchange(ref inventoryChanged,1);
            Interlocked.Exchange(ref changed,1);
        }
        internal Feed(bool isClaude, string directory, string status)
        {
            claude = isClaude; root = directory; statusFile = status;
        }
        internal static Feed Default(bool claude)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string config = Environment.GetEnvironmentVariable(claude ? "CLAUDE_CONFIG_DIR" : "CODEX_HOME");
            if (String.IsNullOrWhiteSpace(config)) config = Path.Combine(home, claude ? ".claude" : ".codex");
            return new Feed(claude, Path.Combine(config, claude ? "projects" : "sessions"),
                Path.Combine(home, ".claude-monitor", "statusline", "latest.json"));
        }
        void Discover(DateTime now)
        {
            nextDiscovery = now.AddSeconds(45);
            discoveryFault = false;
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var dirs = new Stack<string>();
            dirs.Push(root);
            missing = false;
            while (dirs.Count > 0)
            {
                string dir = dirs.Pop();
                try
                {
                    var folder = new DirectoryInfo(dir);
                    if ((folder.Attributes & FileAttributes.ReparsePoint) != 0 && folder.Exists) continue;
                    foreach (var item in folder.EnumerateFileSystemInfos())
                    {
                        if ((item.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        if (item is DirectoryInfo) { dirs.Push(item.FullName); continue; }
                        if (!item.Extension.Equals(".jsonl", StringComparison.OrdinalIgnoreCase) ||
                            item.LastWriteTimeUtc < now.AddHours(claude ? -6 : -24)) continue;
                        keep.Add(item.FullName);
                        if (!files.ContainsKey(item.FullName)) files.Add(item.FullName, new Cursor());
                    }
                }
                catch (DirectoryNotFoundException) { if (dir == root) missing = true; }
                catch (FileNotFoundException) { if (dir == root) missing = true; }
                catch (UnauthorizedAccessException) { discoveryFault = true; }
                catch (IOException) { discoveryFault = true; }
            }
            if (!discoveryFault)
                foreach (string path in files.Keys.Where(k => !keep.Contains(k)).ToArray()) files.Remove(path);
        }
        internal Reading Poll(DateTime now)
        {
            Interlocked.Exchange(ref changed,0);
            if (Interlocked.Exchange(ref inventoryChanged,0) != 0 || now >= nextDiscovery) Discover(now);
            var result = new Reading { Missing = missing, Fault = discoveryFault };
            var paths = files.Keys.ToArray();
            int budget = 8 * Chunk;
            int start = paths.Length == 0 ? 0 : rotation % paths.Length;
            for (int i = 0; i < paths.Length; i++)
            {
                int index = (start + i) % paths.Length;
                string path = paths[index];
                if (budget <= 0) { rotation = index; result.Partial = true; break; }
                try
                {
                    var meta = new FileInfo(path);
                    if (!meta.Exists) { files.Remove(path); continue; }
                    if ((meta.Attributes & FileAttributes.ReparsePoint) != 0) { files.Remove(path); continue; }
                    var c = files[path];
                    if (meta.Length < c.ObservedSize || (c.ObservedSize >= 0 &&
                        (meta.CreationTimeUtc != c.Created || (meta.Length == c.ObservedSize && meta.LastWriteTimeUtc != c.Write))))
                        files[path] = c = new Cursor();
                    if (c.ObservedSize < 0 && !claude && meta.Length > 2 * Chunk)
                    { c.Offset = meta.Length - 2 * Chunk; c.Drop = true; }
                    c.ObservedSize = meta.Length; c.Created = meta.CreationTimeUtc; c.Write = meta.LastWriteTimeUtc;
                    if (meta.Length > c.Offset) budget -= Read(path, c, now, Math.Min(budget, Chunk));
                    c.Pending = c.Offset < c.ObservedSize;
                    result.Partial |= c.Pending;
                }
                catch (UnauthorizedAccessException) { result.Fault = true; }
                catch (IOException) { result.Fault = true; }
            }
            if (claude)
            {
                var merged = new Dictionary<string, Entry>();
                foreach (var c in files.Values)
                {
                    foreach (string id in c.Entries.Where(p => p.Value.Time <= now.AddHours(-5)).Select(p => p.Key).ToArray())
                        c.Entries.Remove(id);
                    foreach (var pair in c.Entries)
                    {
                        Entry prev;
                        if (!merged.TryGetValue(pair.Key, out prev) || pair.Value.Time > prev.Time ||
                            (pair.Value.Time == prev.Time && pair.Value.Tokens > prev.Tokens)) merged[pair.Key] = pair.Value;
                    }
                }
                if (merged.Count > 0)
                {
                    result.Tokens = merged.Values.Sum(e => e.Tokens);
                    result.Activity = merged.Values.Max(e => e.Time);
                }
                ReadStatus(result, now);
            }
            else
            {
                foreach (var c in files.Values)
                {
                    if (c.TokenTime > result.Activity)
                    { result.Activity = c.TokenTime; result.Tokens = c.Tokens; }
                    if (c.LimitTime > result.Captured)
                    { result.Captured = c.LimitTime; result.Short = c.Short; result.Week = c.Week; }
                }
            }
            result.Short = Window.Fresh(result.Short, result.Captured, now);
            result.Week = Window.Fresh(result.Week, result.Captured, now);
            var latest = new Dictionary<string,LocalSession>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                var cursor = file.Value;
                if (cursor.CompletedAt > result.CompletedAt) result.CompletedAt = cursor.CompletedAt;
                foreach (string id in cursor.Requests.Where(p => p.Value <= now).Select(p => p.Key).ToArray())
                    cursor.Requests.Remove(id);
                if (cursor.SignalAt <= now.AddMinutes(-10)) continue;
                bool waiting = cursor.Requests.Count > 0;
                var session = new LocalSession(claude,file.Key,waiting ? cursor.Requests.Values.Min().AddMinutes(-10) : DateTime.MinValue,
                    waiting ? cursor.Requests.Values.Max() : DateTime.MinValue,cursor.SessionId,cursor.ConflictingSession,
                    cursor.SignalAt,cursor.BusyUntil,cursor.PromptAt,cursor.Project);
                LocalSession previous;
                if (!latest.TryGetValue(session.Key,out previous) || session.LastActivity > previous.LastActivity ||
                    (session.LastActivity == previous.LastActivity && session.State(now) == PetActivity.Idle))
                    latest[session.Key] = session;
            }
            foreach (var session in latest.Values)
            {
                if (session.PromptAt > result.PromptAt) result.PromptAt = session.PromptAt;
                if (session.BusyUntil > result.BusyUntil) result.BusyUntil = session.BusyUntil;
                if (session.Until > result.WaitingUntil) result.WaitingUntil = session.Until;
                if (session.State(now) != PetActivity.Idle) result.Sessions.Add(session);
            }
            return result;
        }
        int Read(string path, Cursor c, DateTime now, int limit)
        {
            int received = 0;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                stream.Position = c.Offset;
                int count;
                while (received < limit && (count = stream.Read(buffer, 0, Math.Min(buffer.Length, limit - received))) > 0)
                {
                    int begin = 0;
                    while (begin < count)
                    {
                        int end = Array.IndexOf(buffer, (byte)10, begin, count - begin);
                        int length = (end < 0 ? count : end) - begin;
                        if (c.Line.Length + length > MaxLine) { c.Line.SetLength(0); c.Drop = true; }
                        if (!c.Drop) c.Line.Write(buffer, begin, length);
                        if (end < 0) break;
                        if (!c.Drop) Parse(c, now);
                        c.Line.SetLength(0);
                        if (c.Line.Capacity > 65536) c.Line.Capacity = 0;
                        c.Drop = false;
                        begin = end + 1;
                    }
                    c.Offset += count; received += count; BytesRead += count;
                }
            }
            return received;
        }
        void Parse(Cursor c, DateTime now)
        {
            var bytes = c.Line.GetBuffer();
            int size = (int)c.Line.Length;
            if (!(claude ? HasField(bytes,size,ClaudeMarker) || HasField(bytes,size,UserMarker) ||
                HasField(bytes,size,AssistantMarker) || HasField(bytes,size,DurationMarker) : HasField(bytes,size,EventMarker) ||
                (c.Requests.Count != 0 && HasField(bytes,size,CallOutputMarker)) ||
                HasField(bytes,size,QuestionMarker) || HasField(bytes,size,QualifiedQuestionMarker) ||
                HasField(bytes,size,SessionMarker))) return;
            string line = Encoding.UTF8.GetString(bytes, 0, size);
            object record;
            try { record = json.DeserializeObject(line.TrimStart('\uFEFF')); }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            DateTime when = Fields.Time(record);
            if (when == DateTime.MinValue || when > now.AddSeconds(2)) return;
            string type = Fields.Get(record, "type") as string;
            if (c.Project == null)
            {
                string cwd = claude ? Fields.Get(record,"cwd") as string :
                    type == "session_meta" ? Fields.Get(Fields.Get(record,"payload"),"cwd") as string : null;
                if (!String.IsNullOrWhiteSpace(cwd))
                {
                    string clean = cwd.TrimEnd('/','\\');
                    int split = clean.LastIndexOfAny(new[] { '/', '\\' });
                    string leaf = clean.Substring(split+1);
                    if (leaf.Length > 0 && leaf.Length <= 255 && !leaf.Any(Char.IsControl)) c.Project = leaf;
                }
            }
            string session = claude ? Fields.Get(record,"sessionId") as string :
                type == "session_meta" ? Fields.Get(Fields.Get(record,"payload"),"id") as string : null;
            Guid sessionId;
            if (Guid.TryParseExact(session,"D",out sessionId))
            {
                if (c.SessionId != Guid.Empty && c.SessionId != sessionId) c.ConflictingSession = true;
                c.SessionId = sessionId;
            }
            if (when > now.AddMinutes(-10))
                TrackActivity(c, record, type, when > now ? now : when);
            if (when > now) return;
            if (claude)
            {
                if (type != "assistant" || when <= now.AddHours(-5)) return;
                object msg = Fields.Get(record, "message"), usage = Fields.Get(msg, "usage");
                string id = Fields.Get(msg, "id") as string;
                if (String.IsNullOrEmpty(id) || id.Length > 256) return;
                long? input = Fields.Count(usage, "input_tokens"), output = Fields.Count(usage, "output_tokens");
                if (!input.HasValue && !output.HasValue) return;
                long total = input.GetValueOrDefault() + output.GetValueOrDefault() +
                    Fields.Count(usage, "cache_read_input_tokens").GetValueOrDefault() +
                    Fields.Count(usage, "cache_creation_input_tokens").GetValueOrDefault();
                Entry old;
                if (!c.Entries.TryGetValue(id, out old) || when > old.Time || (when == old.Time && total > old.Tokens))
                    c.Entries[id] = new Entry { Time = when, Tokens = total };
                return;
            }
            object body = Fields.Get(record, "payload");
            if (type != "event_msg" || Fields.Get(body, "type") as string != "token_count") return;
            object info = Fields.Get(body, "info");
            long? n = Fields.Count(Fields.Get(info, "last_token_usage"), "total_tokens");
            if (n.HasValue && when >= c.TokenTime) { c.Tokens = n; c.TokenTime = when; }
            object limits = Fields.Get(body, "rate_limits");
            string bucket = Fields.Get(limits, "limit_id") as string;
            if (limits == null || (bucket != null && bucket != "codex") || when < c.LimitTime) return;
            c.LimitTime = when; c.Short = null; c.Week = null;
            foreach (string key in new[] { "primary", "secondary" })
            {
                object w = Fields.Get(limits, key);
                long? minutes = Fields.Count(w, "window_minutes");
                if (minutes == 300) c.Short = Window.Parse(w, "used_percent");
                if (minutes == 10080) c.Week = Window.Parse(w, "used_percent");
            }
        }
        void TrackActivity(Cursor c, object record, string type, DateTime when)
        {
            if (when < c.SignalAt) return;
            bool prompt = false, finished = false, progress = false;
            if (claude)
            {
                object msg = Fields.Get(record,"message");
                if (type == "user")
                {
                    if (Object.Equals(Fields.Get(record,"isMeta"),true) || Object.Equals(Fields.Get(record,"isSidechain"),true) ||
                        Object.Equals(Fields.Get(record,"isCompactSummary"),true)) return;
                    object content = Fields.Get(msg,"content");
                    var blocks = content as object[];
                    bool tool = Fields.Get(record,"toolUseResult") != null || (blocks != null &&
                        blocks.Any(b => Fields.Get(b,"type") as string == "tool_result"));
                    prompt = !tool && (content is string || (blocks != null && blocks.Any(b => {
                        string k = Fields.Get(b,"type") as string; return k == "text" || k == "image" || k == "document";
                    })));
                    bool answered = false;
                    if (tool && blocks != null)
                        foreach (var b in blocks)
                            if (Fields.Get(b,"type") as string == "tool_result")
                                answered |= Resolve(c,Fields.Get(b,"tool_use_id"));
                    progress = answered || (tool && when <= c.BusyUntil);
                }
                else if (type == "assistant")
                {
                    var blocks = Fields.Get(msg,"content") as object[];
                    if (blocks != null && !Object.Equals(Fields.Get(record,"isMeta"),true) &&
                        !Object.Equals(Fields.Get(record,"isSidechain"),true))
                        foreach (var b in blocks)
                        {
                            string name = Fields.Get(b,"name") as string;
                            if (Fields.Get(b,"type") as string == "tool_use" && (name == "AskUserQuestion" || name == "ExitPlanMode"))
                                AwaitDecision(c,Fields.Get(b,"id"),when);
                        }
                    string stop = Fields.Get(msg,"stop_reason") as string;
                    if ((stop == "end_turn" || stop == "stop_sequence") && !Object.Equals(Fields.Get(record,"isApiErrorMessage"),true) &&
                        !Object.Equals(Fields.Get(record,"isSidechain"),true) && !Object.Equals(Fields.Get(record,"isMeta"),true))
                        c.CompletedAt = when;
                    finished = Object.Equals(Fields.Get(record,"isApiErrorMessage"),true) ||
                        (stop != null && stop != "tool_use" && stop != "pause_turn");
                    progress = !finished;
                }
                else finished = type == "system" && Fields.Get(record,"subtype") as string == "turn_duration";
            }
            else
            {
                object payload = Fields.Get(record,"payload");
                string kind = Fields.Get(payload,"type") as string, id = Fields.Get(payload,"turn_id") as string;
                object call = Fields.Get(payload,"call_id");
                if (type == "response_item")
                {
                    string name = Fields.Get(payload,"name") as string;
                    if (kind == "function_call" && (name == "request_user_input" || name == "functions.request_user_input"))
                        AwaitDecision(c,call,when);
                    else if (kind != "function_call_output" || !Resolve(c,call)) return;
                    c.SignalAt = when; c.BusyUntil = when.AddMinutes(10);
                    return;
                }
                if (type != "event_msg") return;
                prompt = kind == "user_message" || kind == "task_started" || kind == "turn_started";
                finished = kind == "task_complete" || kind == "turn_complete" || kind == "turn_aborted";
                if (id != null && c.TurnId != null && id != c.TurnId && !prompt) return;
                if (kind == "task_complete" || kind == "turn_complete") c.CompletedAt = when;
                if ((kind == "task_started" || kind == "turn_started") && (id == null || id != c.TurnId))
                    c.Requests.Clear();
                if (kind == "exec_approval_request" || kind == "apply_patch_approval_request" ||
                    kind == "request_permissions" || kind == "request_user_input")
                {
                    AwaitDecision(c,call,when);
                    c.SignalAt = when; c.BusyUntil = when.AddMinutes(10);
                    return;
                }
                if (prompt && (id != null || kind != "user_message")) c.TurnId = id;
                progress = (kind == "token_count" || kind == "agent_message") && when <= c.BusyUntil;
                if (kind == "exec_command_begin" || kind == "exec_command_end" ||
                    kind == "patch_apply_begin" || kind == "patch_apply_end")
                    progress = Resolve(c,call);
            }
            if (!(prompt || finished || progress)) return;
            if (finished || (claude && prompt)) c.Requests.Clear();
            c.SignalAt = when;
            if (prompt) c.PromptAt = when;
            c.BusyUntil = finished ? DateTime.MinValue : when.AddMinutes(10);
        }
        static void AwaitDecision(Cursor cursor, object rawId, DateTime when)
        {
            string id = rawId as string;
            if (!String.IsNullOrEmpty(id) && id.Length <= 256) cursor.Requests[id] = when.AddMinutes(10);
        }
        static bool Resolve(Cursor cursor, object rawId)
        {
            return rawId is string && cursor.Requests.Remove((string)rawId);
        }
        static readonly byte[] ClaudeMarker = Encoding.ASCII.GetBytes("\"usage\""),
            UserMarker = Encoding.ASCII.GetBytes("\"user\""), AssistantMarker = Encoding.ASCII.GetBytes("\"assistant\""),
            DurationMarker = Encoding.ASCII.GetBytes("\"turn_duration\""), EventMarker = Encoding.ASCII.GetBytes("\"event_msg\""),
            CallOutputMarker = Encoding.ASCII.GetBytes("\"function_call_output\""), QuestionMarker = Encoding.ASCII.GetBytes("\"request_user_input\""),
            QualifiedQuestionMarker = Encoding.ASCII.GetBytes("\"functions.request_user_input\""),
            SessionMarker = Encoding.ASCII.GetBytes("\"session_meta\"");
        static bool HasField(byte[] bytes, int size, byte[] marker)
        {
            int start = 0;
            while (start <= size - marker.Length)
            {
                int hit = Array.IndexOf(bytes, marker[0], start, size - start - marker.Length + 1);
                if (hit < 0) return false;
                int i = 1;
                while (i < marker.Length && bytes[hit+i] == marker[i]) i++;
                if (i == marker.Length) return true;
                start = hit + 1;
            }
            return false;
        }
        void ReadStatus(Reading r, DateTime now)
        {
            if (String.IsNullOrEmpty(statusFile)) return;
            try
            {
                var f = new FileInfo(statusFile);
                if (!f.Exists || f.Length > 32768 || (f.Attributes & FileAttributes.ReparsePoint) != 0)
                { statusSize = -1; return; }
                if (f.Length != statusSize || f.LastWriteTimeUtc != statusWrite)
                {
                    object record = json.DeserializeObject(File.ReadAllText(statusFile));
                    long? captured = Fields.Count(record, "captured_at_epoch");
                    if (!captured.HasValue || captured > 253402300799L) { statusSize = -1; return; }
                    statusCapture = Fields.Epoch.AddSeconds(captured.Value);
                    object w = Fields.Get(record, "rate_limits");
                    statusShort = Window.Parse(Fields.Get(w, "five_hour"), "used_percentage");
                    statusWeek = Window.Parse(Fields.Get(w, "seven_day"), "used_percentage");
                    statusWrite = f.LastWriteTimeUtc; statusSize = f.Length;
                }
                r.Captured = statusCapture;
                r.Short = statusShort; r.Week = statusWeek;
            }
            catch (IOException) { r.Fault = true; }
            catch (UnauthorizedAccessException) { r.Fault = true; }
            catch (ArgumentException) { r.Fault = true; }
            catch (InvalidOperationException) { r.Fault = true; }
        }
    }
}
