using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Duo
{
    internal sealed partial class Desktop
    {
        readonly ActivityNotices leftNotice = new ActivityNotices(), rightNotice = new ActivityNotices();
        readonly ToolStripMenuItem snooze = new ToolStripMenuItem { Tag = UiLabel.Snooze };
        ToolStripMenuItem decisions, wake, update;
        Rectangle bubbleHit;
        DateTime nextUpdateCheck = DateTime.UtcNow.AddSeconds(30);
        string availableRevision;
        bool checking, installing;
        internal Action<string> LaunchSession = LaunchRegistered;
        internal Func<string> FetchRevision = Updates.PublishedRevision;
        EventWaitHandle updateReady;
        RegisteredWaitHandle updateListener;

        void AddDailyCommands()
        {
            AddCommand(UiLabel.OpenDecision,delegate { OpenDecisions(); });
            decisions = (ToolStripMenuItem)menu.Items[menu.Items.Count-1];
            foreach (int minutes in new[] { 15,30,60 })
            {
                var item = new ToolStripMenuItem { Tag = minutes };
                item.Click += delegate { StartSnooze(minutes,DateTime.UtcNow); };
                snooze.DropDownItems.Add(item);
            }
            menu.Items.Add(snooze);
            AddCommand(UiLabel.Wake,delegate { Reveal(); });
            wake = (ToolStripMenuItem)menu.Items[menu.Items.Count-1];
            Toggle(UiLabel.AutoUpdate,prefs.CheckUpdates,delegate(bool on) {
                prefs.CheckUpdates = on;
                if (on) nextUpdateCheck = DateTime.UtcNow.AddSeconds(1);
            });
            AddCommand(UiLabel.CheckUpdate,async delegate {
                if (availableRevision == null) await CheckUpdate(true);
                else StartUpdate();
            });
            update = (ToolStripMenuItem)menu.Items[menu.Items.Count-1];
            menu.Opening += delegate { DailyLabels(); };
        }
        void DailyLabels()
        {
            foreach (ToolStripMenuItem item in snooze.DropDownItems)
                item.Text = ui.Format(UiLabel.Minutes,item.Tag);
            wake.Visible = Sleeping(DateTime.UtcNow);
            decisions.Enabled = !pause.Checked && Pending(DateTime.UtcNow).Length > 0;
            update.Text = ui[installing ? UiLabel.Updating : checking ? UiLabel.Checking :
                availableRevision == null ? UiLabel.CheckUpdate : UiLabel.InstallUpdate];
            update.Enabled = !installing && !checking;
        }
        bool Sleeping(DateTime now)
        {
            return prefs.SnoozeUtcTicks > now.Ticks && prefs.SnoozeUtcTicks <= DateTime.MaxValue.Ticks;
        }
        internal void StartSnooze(int minutes,DateTime now)
        {
            prefs.SnoozeUtcTicks = now.AddMinutes(minutes).Ticks;
            hiddenForPresentation = false; Save(); Hide(); RefreshStatusText(); DailyLabels();
        }
        void CancelSnooze()
        {
            if (prefs.SnoozeUtcTicks == 0) return;
            prefs.SnoozeUtcTicks = 0; Save(); RefreshStatusText(); DailyLabels();
        }
        internal void TickDaily(DateTime now)
        {
            if (prefs.SnoozeUtcTicks != 0 && !Sleeping(now))
            {
                CancelSnooze();
                hiddenForPresentation = true;
                CheckPresentation();
            }
            // Fixture windows use private settings files and must stay offline.
            if (preferencesFile == null && prefs.CheckUpdates && !checking && !installing && now >= nextUpdateCheck)
                ScheduleUpdateCheck();
        }
        async void ScheduleUpdateCheck() { await CheckUpdate(false); }
        internal async Task CheckUpdate(bool manual)
        {
            if (checking || installing || closed) return;
            checking = true; DailyLabels();
            try
            {
                string revision = await Task.Run(FetchRevision);
                if (closed) return;
                string installed = Updates.InstalledRevision();
                if (installed == null && !manual && !Updates.Valid(prefs.FirstSeenRevision))
                { prefs.FirstSeenRevision = revision; Save(); }
                string baseline = installed ?? (manual ? null : prefs.FirstSeenRevision);
                availableRevision = revision == baseline ? null : revision;
                nextUpdateCheck = DateTime.UtcNow.AddHours(6);
                if (availableRevision == null && manual)
                    MessageBox.Show(this,ui[UiLabel.UpToDate],"DUO",MessageBoxButtons.OK,MessageBoxIcon.Information);
                if (availableRevision != null && (manual || prefs.NotifiedRevision != revision))
                {
                    if (manual) StartUpdate();
                    else
                    {
                        if (!Sleeping(DateTime.UtcNow) && !hiddenForPresentation) {
                            tray.ShowBalloonTip(5000,"DUO",ui[UiLabel.UpdateFound],ToolTipIcon.Info);
                            prefs.NotifiedRevision = revision; Save();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!(ex is System.Net.WebException || ex is IOException || ex is InvalidDataException ||
                    ex is ArgumentException || ex is InvalidOperationException)) throw;
                nextUpdateCheck = DateTime.UtcNow.AddHours(1);
                if (manual && !closed) MessageBox.Show(this,ui[UiLabel.UpdateFailed],"DUO",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
            finally { checking = false; if (!closed) DailyLabels(); }
        }
        void StartUpdate()
        {
            if (installing || !Updates.Valid(availableRevision) ||
                MessageBox.Show(this,ui[UiLabel.UpdateConfirm],"DUO",MessageBoxButtons.YesNo,MessageBoxIcon.Question) != DialogResult.Yes) return;
            int pid = Process.GetCurrentProcess().Id;
            try
            {
                installing = true;
                updateReady = new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\DUO-update-"+pid);
                updateListener = ThreadPool.RegisterWaitForSingleObject(updateReady,delegate {
                    try { BeginInvoke(new Action(Close)); } catch (InvalidOperationException) { }
                },null,Timeout.Infinite,true);
                var helper = Updates.Launch(availableRevision,pid);
                helper.Exited += delegate {
                    helper.Dispose();
                    try { BeginInvoke(new Action(delegate { if (!closed) { installing = false; ReleaseUpdate(); DailyLabels(); } })); }
                    catch (InvalidOperationException) { }
                };
                helper.EnableRaisingEvents = true;
            }
            catch (Win32Exception) { installing = false; ReleaseUpdate(); MessageBox.Show(this,ui[UiLabel.UpdateFailed],"DUO"); }
            DailyLabels();
        }
        void ReleaseUpdate()
        {
            if (updateListener != null) { updateListener.Unregister(null); updateListener = null; }
            if (updateReady != null) { updateReady.Dispose(); updateReady = null; }
        }
        LocalSession[] Pending(DateTime now)
        {
            return c.Sessions.Concat(x.Sessions).Where(s => s.Until > now).OrderBy(s => s.Since).ToArray();
        }
        string SessionLabel(LocalSession s,DateTime now)
        {
            int age = Math.Max(0,(int)(now-s.Since).TotalMinutes);
            return s.Provider + " · " + ui[UiLabel.WaitingState] + " · " + ui.Format(UiLabel.Minutes,age) +
                (s.Id == Guid.Empty ? "" : " · "+s.Id.ToString("D").Substring(0,8));
        }
        string PendingHint(DateTime now)
        {
            return String.Join("\n",Pending(now).Select(s => SessionLabel(s,now))) + "\n" + ui[UiLabel.OpenDecision];
        }
        void OpenDecisions()
        {
            var now = DateTime.UtcNow;
            var pending = Pending(now);
            if (pause.Checked || pending.Length == 0) return;
            if (pending.Length == 1) { OpenSession(pending[0]); return; }
            var choices = new ContextMenuStrip();
            foreach (var s in pending) choices.Items.Add(SessionLabel(s,now),null,delegate { OpenSession(s); });
            choices.Closed += delegate { BeginInvoke(new Action(choices.Dispose)); };
            choices.Show(System.Windows.Forms.Cursor.Position);
        }
        bool CanOpenSession(LocalSession session,bool pendingOnly)
        {
            if (closed || pause.Checked) return false;
            var now = DateTime.UtcNow;
            return c.Sessions.Concat(x.Sessions).Any(s => s.Key == session.Key && s.State(now) != PetActivity.Idle &&
                (!pendingOnly || (s.Until > now && s.Since == session.Since)));
        }
        async void OpenSession(LocalSession session,bool pendingOnly = true)
        {
            try
            {
                if (!CanOpenSession(session,pendingOnly)) return;
                if (session.FocusIdentifiedTerminal()) return;
                string index = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Claude","claude-code-sessions");
                string link = await Task.Run(() => session.Link(index));
                if (!CanOpenSession(session,pendingOnly)) return;
                if (link != null) { LaunchSession(link); return; }
            }
            catch (Exception ex) {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is Win32Exception ||
                    ex is InvalidOperationException || ex is System.Security.SecurityException)) throw;
            }
            if (!closed) MessageBox.Show(this,ui[UiLabel.SessionUnavailable] + "\n\n"+session.Provider+" · "+
                (session.Id == Guid.Empty ? "—" : session.Id.ToString("D")),ui[pendingOnly ? UiLabel.OpenDecision : UiLabel.OngoingSessions],MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        static void LaunchRegistered(string link)
        {
            using (var key = Registry.ClassesRoot.OpenSubKey(new Uri(link).Scheme))
            {
                if (key == null) throw new InvalidOperationException("Desktop client unavailable.");
                Process.Start(new ProcessStartInfo(link) { UseShellExecute = true });
            }
        }
    }
}
