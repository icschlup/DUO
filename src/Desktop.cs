using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace Duo
{
    internal sealed class Preferences
    {
        public bool Hud { get; set; }
        public bool Animate { get; set; }
        public bool Playful { get; set; }
        public bool Pin { get; set; }
        public bool PresentationMode { get; set; }
        public long SnoozeUtcTicks { get; set; }
        public bool CheckUpdates { get; set; }
        public string NotifiedRevision { get; set; }
        public string FirstSeenRevision { get; set; }
        public string Language { get; set; }
        public string Mascot { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public Preferences() { Language = "pt-BR"; Mascot = "duo"; CheckUpdates = true; PresentationMode = true; Playful = true; Animate = true; Pin = true; X = Int32.MinValue; Y = Int32.MinValue; }
        internal static string FileName { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DuoAlien", "preferences.json"); } }
        internal static Preferences Load(string path = null)
        {
            path = path ?? FileName;
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length < 4096)
                {
                    var json = new JavaScriptSerializer();
                    string content = File.ReadAllText(path);
                    var saved = json.Deserialize<Preferences>(content) ?? new Preferences();
                    if (saved.Hud && Fields.Get(json.DeserializeObject(content), "Playful") == null)
                    {
                        saved.Hud = false;
                        if (saved.X != Int32.MinValue) saved.X += 94;
                    }
                    return saved;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return new Preferences();
        }
        internal bool Save(string path = null)
        {
            string target = path ?? FileName, tmp = target + ".tmp";
            for (int attempt=0; attempt<5; attempt++)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(this));
                    if (File.Exists(target)) File.Replace(tmp, target, null); else File.Move(tmp, target);
                    return true;
                }
                catch (IOException) { if (attempt < 4) Thread.Sleep(15*(attempt+1)); }
                catch (UnauthorizedAccessException) { if (attempt < 4) Thread.Sleep(15*(attempt+1)); }
            }
            return false;
        }
    }

    internal sealed partial class Desktop : Form
    {
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        readonly Preferences prefs;
        readonly string preferencesFile;
        readonly Feed cf, xf;
        FileSystemWatcher claudeWatch, codexWatch;
        DateTime nextEventPoll;
        readonly NotifyIcon tray;
        Icon petIcon;
        readonly ToolStripMenuItem mascots = new ToolStripMenuItem { Tag = UiLabel.Mascot };
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolTip help = new ToolTip { AutoPopDelay = 15000 };
        readonly ToolStripMenuItem pause = new ToolStripMenuItem { Tag = UiLabel.Pause };
        readonly ToolStripMenuItem languages = new ToolStripMenuItem { Tag = UiLabel.Language };
        UiText ui;
        readonly System.Windows.Forms.Timer polling = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer animation = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer presentation = new System.Windows.Forms.Timer { Interval = 1000 };
        bool hiddenForPresentation, restoring;
        readonly Font head = new Font("Segoe UI", 10, FontStyle.Bold);
        readonly Font body = new Font("Segoe UI", 9);
        readonly Font small = new Font("Segoe UI", 8);
        readonly Font digits = new Font("Consolas", 10, FontStyle.Bold);
        readonly Font handFont = new Font("Consolas", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        internal const int HandMargin = 32;
        static readonly Color Key = Color.Magenta, Panel = Color.FromArgb(26, 35, 39),
            Muted = Color.FromArgb(172, 190, 190), Bright = Color.FromArgb(239, 246, 241);
        Reading c = new Reading(), x = new Reading();
        bool busy, closed, ready, pressed, dragging;
        Point pressScreen, origin, playHome, portalExit, playPointer;
        readonly Random random = new Random();
        readonly Button optionsButton, collapseButton;
        readonly ToolStripMenuItem panelToggle;
        const int ExitFrame = 15, RunFrame = 22;
        int playStep, playTravel, runSteps, nextDirection = 1;
        int clawOffset;
        bool manualPlay;
        DateTime nextPlay = DateTime.UtcNow.AddSeconds(45);
        int frame, idleSeconds = 2;
        int hoverRow = -1;
        Rectangle leftHandHit, rightHandHit;
        Point? pointer;
        internal Desktop(Preferences preferences, Feed claude, Feed codex, string settingsPath = null)
        {
            prefs = preferences; cf = claude; xf = codex; preferencesFile = settingsPath;
            ui = new UiText(prefs.Language);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false;
            DoubleBuffered = true; KeyPreview = true; BackColor = Key; TransparencyKey = Key;
            StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            if (prefs.Mascot != "hal" && prefs.Mascot != "byte") prefs.Mascot = "duo";
            tray = new NotifyIcon { ContextMenuStrip = menu };
            UpdatePetIcon();
            tray.Visible = true;
            tray.DoubleClick += delegate { Reveal(); };
            AddCommand(UiLabel.Show, delegate { Reveal(); });
            AddCommand(UiLabel.Hide, delegate { HideByUser(); });
            menu.Items.Add(new ToolStripSeparator());
            optionsButton = PanelButton(170, 77, delegate { menu.Show(optionsButton, 0, optionsButton.Height); });
            collapseButton = PanelButton(250, 34, delegate { panelToggle.Checked = false; });
            collapseButton.Text = "−";
            panelToggle = Toggle(UiLabel.Panel, prefs.Hud, delegate(bool on) {
                EndPlay(true);
                int center = Left + Width / 2;
                prefs.Hud = on;
                LayoutPet();
                Left = center - Width / 2;
                Clamp(); RememberPosition(); SetHint();
            });
            Toggle(UiLabel.Animate, prefs.Animate, delegate(bool on) { prefs.Animate = on; EndPlay(true); AnimationSpeed(); });
            Toggle(UiLabel.Playful, prefs.Playful, delegate(bool on) { prefs.Playful = on; EndPlay(true); });
            AddCommand(UiLabel.Play, delegate {
                if (prefs.Hud) panelToggle.Checked = false;
                Reveal();
                if (prefs.Playful && prefs.Animate && !pause.Checked)
                {
                    menu.Close();
                    EndPlay(true);
                    manualPlay = true;
                    AdvancePlay(DateTime.UtcNow);
                }
                else tray.ShowBalloonTip(3000, "DUO", ui[UiLabel.PlayHint], ToolTipIcon.Info);
            });
            Toggle(UiLabel.Pin, prefs.Pin, delegate(bool on) { prefs.Pin = on; TopMost = on; });
            Toggle(UiLabel.Presentation, prefs.PresentationMode, delegate(bool on) {
                prefs.PresentationMode = on; CheckPresentation();
            });
            pause.CheckOnClick = true; pause.CheckedChanged += delegate
            {
                EndPlay(true);
                if (pause.Checked) { panelClock = DateTime.UtcNow; polling.Stop(); } else Schedule(1);
                RefreshSessionPanel(DateTime.UtcNow);
                AnimationSpeed(); Invalidate();
            };
            menu.Items.Add(pause);
            AddDailyCommands();
            AddMascot("duo","DUO");
            AddMascot("hal","HAL 9000");
            AddMascot("byte","Byte");
            menu.Items.Add(mascots);
            for (int i = 0; i < UiText.Codes.Length; i++)
            {
                string code = UiText.Codes[i];
                var choice = new ToolStripMenuItem(UiText.Names[i]) { Tag = code };
                choice.Click += delegate { prefs.Language = code; ui = new UiText(code); ApplyLanguage(); Save(); };
                languages.DropDownItems.Add(choice);
            }
            menu.Items.Add(languages);
            menu.Items.Add(new ToolStripSeparator());
            AddCommand(UiLabel.About, delegate { ShowAbout(); });
            AddCommand(UiLabel.Quit, delegate { Close(); });
            InitializeSessionPanel();
            ApplyLanguage();
            ContextMenuStrip = menu;
            LayoutPet(); TopMost = prefs.Pin;
            var desktop = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(desktop.Right - Width - 24, desktop.Bottom - Height - 24);
            if (prefs.X != Int32.MinValue)
            {
                var saved = new Rectangle(prefs.X, prefs.Y, prefs.Hud ? Width : 108, Height);
                if (Screen.AllScreens.Any(s => s.WorkingArea.Contains(saved)))
                {
                    Location = new Point(saved.Left - (prefs.Hud ? 0 : HandMargin), saved.Top);
                    Clamp();
                }
            }
            polling.Tick += async delegate { polling.Stop(); await Collect(); };
            animation.Tick += delegate {
                DateTime now = DateTime.UtcNow;
                if (!busy && now >= nextEventPoll && (cf.HasChanges || xf.HasChanges)) Schedule(1);
                frame = (frame + 1) % 276; AdvancePlay(now);
                Invalidate(new Rectangle(0, 0, Width, prefs.Hud ? 88 : Height));
            };
            presentation.Tick += delegate {
                var now = DateTime.UtcNow; TickDaily(now); CheckPresentation();
                if (Visible && prefs.Hud) RefreshSessionPanel(now);
            };
            Shown += delegate { LayoutPet(); Clamp(); Schedule(1); AnimationSpeed(); presentation.Start(); if (Sleeping(DateTime.UtcNow)) Hide(); };
            VisibleChanged += delegate { EndPlay(true); AnimationSpeed(); };
            menu.Opening += delegate { EndPlay(false); };
            MouseEnter += delegate {
                if (!manualPlay && (playStep == 0 || System.Windows.Forms.Cursor.Position != playPointer)) EndPlay(false);
                SetHint();
            };
            MouseLeave += delegate { pointer = null; hoverRow = -1; SetHint(); };
            MouseDown += delegate(object sender, MouseEventArgs e) {
                if (e.Button != MouseButtons.Left) return;
                pressScreen = PointToScreen(e.Location); EndPlay(false);
                pressed = true; dragging = false; origin = Location; Capture = true;
            };
            MouseMove += delegate(object sender, MouseEventArgs e) {
                if (pressed)
                {
                    Point cursor = PointToScreen(e.Location);
                    Size delta = new Size(cursor.X - pressScreen.X, cursor.Y - pressScreen.Y);
                    if (Math.Abs(delta.Width) >= SystemInformation.DragSize.Width / 2 ||
                        Math.Abs(delta.Height) >= SystemInformation.DragSize.Height / 2) dragging = true;
                    if (dragging) Location = origin + delta;
                    return;
                }
                int row = !prefs.Hud || e.Y < 134 ? 0 : e.Y < 180 ? 1 : 2;
                pointer = e.Location;
                int hit = bubbleHit.Contains(e.Location) ? -4 : leftHandHit.Contains(e.Location) ? -2 : rightHandHit.Contains(e.Location) ? -3 : row;
                if (hit != hoverRow) { hoverRow = hit; SetHint(); }
            };
            MouseUp += delegate(object sender, MouseEventArgs e) {
                if (e.Button != MouseButtons.Left || !pressed) return;
                bool moved = dragging;
                pressed = dragging = false; Capture = false;
                if (moved) { Clamp(); RememberPosition(); Save(); }
                else if (bubbleHit.Contains(e.Location) && e.Clicks == 1) OpenDecisions();
                else if (e.Y < 88 && e.Clicks == 1) panelToggle.Checked = !prefs.Hud;
            };
            MouseCaptureChanged += delegate { if (!Capture) pressed = dragging = false; };
            KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Escape) { if (prefs.Hud) panelToggle.Checked = false; else HideByUser(); }
                if (e.KeyCode == Keys.Enter && ActiveControl == null) panelToggle.Checked = !prefs.Hud;
                if (e.KeyCode == Keys.Apps || e.KeyCode == Keys.F10) menu.Show(this, new Point(Width/2, 40));
            };
        }
        void AddCommand(UiLabel label, EventHandler click)
        {
            menu.Items.Add(new ToolStripMenuItem(ui[label], null, click) { Tag = label });
        }
        void UpdatePetIcon()
        {
            var previous = petIcon;
            using (Bitmap bitmap = Alien.IconBitmap(prefs.Mascot))
            {
                IntPtr handle = bitmap.GetHicon();
                try { using (var icon = Icon.FromHandle(handle)) petIcon = (Icon)icon.Clone(); }
                finally { DestroyIcon(handle); }
            }
            Icon = tray.Icon = petIcon;
            if (previous != null) previous.Dispose();
        }
        void AddMascot(string id, string name)
        {
            var item = new ToolStripMenuItem(name) { Checked = prefs.Mascot == id };
            item.Click += delegate {
                if (prefs.Mascot == id) return;
                prefs.Mascot = id;
                foreach (ToolStripMenuItem option in mascots.DropDownItems) option.Checked = option == item;
                UpdatePetIcon(); Invalidate(); Save();
            };
            mascots.DropDownItems.Add(item);
        }
        void ShowAbout()
        {
            using (var dialog = new Form())
            {
                dialog.Text = ui[UiLabel.About] + " · DUO";
                dialog.Icon = petIcon;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = dialog.MinimizeBox = dialog.ShowInTaskbar = false;
                dialog.StartPosition = Visible ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
                dialog.TopMost = TopMost;
                dialog.BackColor = Panel;
                dialog.ForeColor = Bright;
                dialog.Font = body;
                dialog.AutoSize = true;
                dialog.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(18) };
                dialog.Controls.Add(layout);
                Action<string,Font,Color,int> line = (text,font,color,space) => layout.Controls.Add(new Label {
                    Text = text, Font = font, ForeColor = color, AutoSize = true, UseMnemonic = false,
                    MaximumSize = new Size(360,0), Margin = new Padding(0,space,0,0) });
                line("DUO", head, Bright, 0);
                line(ui[UiLabel.Author] + " · Iago (bIGboSs) Schlup", body, Muted, 3);
                line("Codex · ChatGPT",head,Alien.Green,14);
                line(ui[UiLabel.CodexHelp],body,Bright,2);
                line("Claude Code",head,Alien.Orange,12);
                line(ui[UiLabel.ClaudeHelp],body,Bright,2);
                var close = new Button { Text = ui[UiLabel.Close], AutoSize = true, FlatStyle = FlatStyle.Flat,
                    Anchor = AnchorStyles.Right, Margin = new Padding(0,14,0,0), DialogResult = DialogResult.OK };
                layout.Controls.Add(close);
                dialog.AcceptButton = dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }
        void ApplyLanguage()
        {
            Text = ui[UiLabel.Title];
            foreach (ToolStripItem item in menu.Items)
                if (item.Tag is UiLabel) item.Text = ui[(UiLabel)item.Tag];
            DailyLabels();
            foreach (ToolStripMenuItem choice in languages.DropDownItems)
                choice.Checked = (string)choice.Tag == ui.Culture.Name;
            optionsButton.Text = ui[UiLabel.Options];
            optionsButton.AccessibleName = ui[UiLabel.Settings];
            collapseButton.AccessibleName = ui[UiLabel.Collapse];
            help.SetToolTip(optionsButton, optionsButton.AccessibleName);
            help.SetToolTip(collapseButton, collapseButton.AccessibleName);
            RefreshStatusText(); Invalidate();
        }
        Button PanelButton(int left, int width, EventHandler click)
        {
            var button = new Button { FlatStyle = FlatStyle.Flat,
                Bounds = new Rectangle(left, 92, width, 23), BackColor = Panel, ForeColor = Bright, Font = small };
            button.FlatAppearance.BorderColor = Color.FromArgb(70, 91, 90);
            button.Click += click;
            Controls.Add(button);
            return button;
        }
        // Store the original compact sprite anchor so older saved positions still line up.
        void RememberPosition() { prefs.X = Left + (prefs.Hud ? 0 : HandMargin); prefs.Y = Top; }
        void EndPlay(bool goHome)
        {
            bool playing = playStep > 0;
            if (playing)
            {
                Point landing = goHome ? playHome : new Point(Left, Top + clawOffset);
                Bounds = new Rectangle(landing, new Size(Width,88));
            }
            clawOffset = 0;
            playStep = 0;
            manualPlay = false;
            if (playing && !closed) AnimationSpeed();
            nextPlay = DateTime.UtcNow.AddSeconds(45);
            if (!closed) Invalidate();
        }
        internal void AdvancePlay(DateTime now)
        {
            if (prefs.Hud || !prefs.Playful || !prefs.Animate || pause.Checked || pressed || menu.Visible || !Visible) return;
            if (!manualPlay && (c.State(now) != PetActivity.Idle || x.State(now) != PetActivity.Idle ||
                now < leftNotice.CelebrateUntil || now < rightNotice.CelebrateUntil))
            {
                if (playStep > 0) EndPlay(true);
                nextPlay = now.AddSeconds(45);
                return;
            }
            if (playStep == 0)
            {
                if (!manualPlay && (now < nextPlay || Bounds.Contains(System.Windows.Forms.Cursor.Position))) return;
                var area = Screen.FromControl(this).WorkingArea;
                playHome = Location;
                playPointer = System.Windows.Forms.Cursor.Position;
                int right = Math.Max(0, area.Right - Right), left = Math.Max(0, Left - area.Left);
                if (nextDirection > 0 && right < 48) nextDirection = -1;
                else if (nextDirection < 0 && left < 48) nextDirection = 1;
                playTravel = nextDirection * Math.Min(72, nextDirection > 0 ? right : left);
                nextDirection *= -1;
            }
            playStep++;
            if (playStep < ExitFrame && prefs.Mascot == "duo")
                Location = new Point(playHome.X + playTravel * Math.Min(8, playStep) / 8, playHome.Y);
            else if (playStep == ExitFrame)
            {
                var area = Screen.FromControl(this).WorkingArea;
                if (prefs.Mascot == "byte")
                {
                    int rise = Math.Max(0,Math.Min(playHome.Y - area.Top, area.Height / 4));
                    portalExit = new Point(playHome.X, playHome.Y - rise);
                    // One transparent window contains the cat and its entire scratch trail.
                    Bounds = new Rectangle(portalExit,new Size(Width,88 + rise));
                }
                else
                {
                    portalExit = ChooseExit(area, Size, Location);
                    Location = portalExit;
                }
                double dx = playHome.X - portalExit.X, dy = playHome.Y - portalExit.Y;
                runSteps = prefs.Mascot == "byte" ? 64 :
                    Math.Max(18, Math.Min(110, (int)Math.Ceiling(Math.Sqrt(dx*dx + dy*dy) / 28)));
            }
            else if (playStep >= RunFrame)
            {
                int step = playStep - RunFrame + 1;
                if (step >= runSteps) { EndPlay(true); return; }
                if (prefs.Mascot == "byte")
                {
                    // Hold on for two frames, then slip for six.
                    int slip = step / 8 * 6 + Math.Max(0,step % 8 - 2);
                    clawOffset = (playHome.Y - portalExit.Y) * slip / (runSteps / 8 * 6);
                }
                else
                {
                    double t = (double)step / runSteps;
                    if (prefs.Mascot == "hal") t = t*t*(3 - 2*t);
                    Location = new Point(portalExit.X + (int)Math.Round((playHome.X - portalExit.X)*t),
                        portalExit.Y + (int)Math.Round((playHome.Y - portalExit.Y)*t));
                }
            }
            animation.Interval = playStep >= RunFrame ? 40 : 120;
        }
        Point ChooseExit(Rectangle area, Size size, Point entrance)
        {
            int width = Math.Max(0, area.Width - size.Width), height = Math.Max(0, area.Height - size.Height);
            int minDistance = Math.Max(width, height) / 3;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var candidate = new Point(area.Left + random.Next(width + 1), area.Top + random.Next(height + 1));
                if (Math.Max(Math.Abs(candidate.X - entrance.X), Math.Abs(candidate.Y - entrance.Y)) >= minDistance &&
                    Math.Max(Math.Abs(candidate.X - playHome.X), Math.Abs(candidate.Y - playHome.Y)) >= minDistance &&
                    !new Rectangle(candidate, size).Contains(System.Windows.Forms.Cursor.Position)) return candidate;
            }
            return new Point(area.Left + (playHome.X - area.Left < width / 2 ? width : 0),
                area.Top + (playHome.Y - area.Top < height / 2 ? height : 0));
        }
        void Save()
        {
            if (!prefs.Save(preferencesFile)) tray.ShowBalloonTip(3000, "DUO", ui[UiLabel.SaveError], ToolTipIcon.Info);
        }
        ToolStripMenuItem Toggle(UiLabel label, bool initial, Action<bool> change)
        {
            var item = new ToolStripMenuItem(ui[label]) { Tag = label, Checked = initial, CheckOnClick = true };
            item.CheckedChanged += delegate { change(item.Checked); Save(); Invalidate(); };
            menu.Items.Add(item);
            return item;
        }
        void HideByUser() { CancelSnooze(); hiddenForPresentation = false; Hide(); }
        protected override bool ShowWithoutActivation { get { return restoring; } }
        internal void CheckPresentation()
        {
            if (closed || Sleeping(DateTime.UtcNow) || (!Visible && !hiddenForPresentation) || pressed || menu.Visible || !Enabled) return;
            bool full = prefs.PresentationMode && Presentation.IsFullScreen(Screen.FromRectangle(Bounds).Bounds,Handle);
            if (full && Visible) { hiddenForPresentation = true; Hide(); }
            else if (!full && hiddenForPresentation)
            {
                hiddenForPresentation = false; restoring = true;
                try { Show(); Clamp(); } finally { restoring = false; }
            }
        }
        internal void Reveal()
        {
            if (closed) return;
            CancelSnooze();
            if (prefs.PresentationMode && Presentation.IsFullScreen(Screen.FromRectangle(Bounds).Bounds,Handle))
            { hiddenForPresentation = true; Hide(); return; }
            hiddenForPresentation = false; Show(); Clamp(); Activate();
        }
        void Clamp()
        {
            var r = Screen.FromControl(this).WorkingArea;
            Location = new Point(Math.Max(r.Left, Math.Min(Left, r.Right - Width)), Math.Max(r.Top, Math.Min(Top, r.Bottom - Height)));
        }
        void LayoutPet()
        {
            ClientSize = prefs.Hud ? new Size(296,Math.Max(232,ClientSize.Height)) : new Size(108 + 2 * HandMargin, 88);
            optionsButton.Visible = collapseButton.Visible = prefs.Hud;
            RefreshSessionPanel(DateTime.UtcNow);
        }
        void AnimationSpeed()
        {
            animation.Stop();
            if (!Visible || closed || !prefs.Animate || pause.Checked) return;
            animation.Interval = playStep >= RunFrame ? 40 : playStep > 0 ? 120 :
                c.State(DateTime.UtcNow) != PetActivity.Idle || x.State(DateTime.UtcNow) != PetActivity.Idle ? 160 : 430;
            animation.Start();
        }
        void Schedule(int ms) { if (closed || pause.Checked) return; polling.Interval = ms; polling.Start(); }
        async Task Collect()
        {
            if (busy || closed || pause.Checked) return;
            busy = true;
            try
            {
                DateTime now = DateTime.UtcNow;
                nextEventPoll = now.AddSeconds(1);
                if (claudeWatch == null) claudeWatch = cf.Watch();
                if (codexWatch == null) codexWatch = xf.Watch();
                var values = await Task.WhenAll(Task.Run(() => PollSafely(cf,now)), Task.Run(() => PollSafely(xf,now)));
                if (closed || pause.Checked) return;
                c = values[0]; x = values[1]; ready = true;
                leftNotice.Observe(c,now); rightNotice.Observe(x,now);
                RefreshStatusText();
                bool live = c.State(now) != PetActivity.Idle || x.State(now) != PetActivity.Idle;
                idleSeconds = live ? 2 : Math.Min(60, idleSeconds * 2);
                AnimationSpeed(); Invalidate();
            }
            finally
            {
                busy = false;
                Schedule(c.Partial || x.Partial ? 400 : (Visible ? idleSeconds : Math.Max(15, idleSeconds)) * 1000);
            }
        }
        void RefreshStatusText()
        {
            SetHint();
            var now = DateTime.UtcNow;
            RefreshSessionPanel(now);
            AccessibleName = "DUO. Claude · " + ActivityLabel(c.State(now)) + " · " + Summary(c, true) +
                ". Codex · " + ActivityLabel(x.State(now)) + " · " + Summary(x, false);
            tray.Text = ready ? "DUO · Claude " + Quota(c.Short) + " · Codex " + Quota(x.Short) : ui[UiLabel.TrayHint];
            if (Sleeping(now)) tray.Text = "DUO · " + new DateTime(prefs.SnoozeUtcTicks,DateTimeKind.Utc).ToLocalTime().ToString("t",ui.Culture);
        }
        string ResetHint(UiLabel label, Window window)
        {
            return ui[label] + " · " + (window == null ? ui[UiLabel.NoQuota] :
                ui.Format(UiLabel.Reset, window.End.ToLocalTime().ToString("g", ui.Culture)));
        }
        void SetHint()
        {
            var now = DateTime.UtcNow;
            string message = "Claude · " + ActivityLabel(c.State(now)) + " · " + Summary(c, true) + "  |  " + QuotaHint(c) +
                "\nCodex · " + ActivityLabel(x.State(now)) + " · " + Summary(x, false) + "  |  " + QuotaHint(x) + "\n" + ui[UiLabel.Gesture];
            bool left = pointer.HasValue && leftHandHit.Contains(pointer.Value);
            bool right = pointer.HasValue && rightHandHit.Contains(pointer.Value);
            if (pointer.HasValue && bubbleHit.Contains(pointer.Value)) message = PendingHint(now);
            else if (left || right)
            {
                var r = left ? c : x;
                var quota = HandQuota(r,now);
                if (quota != null) message = (left ? "Claude" : "Codex") + " · " + Quota(quota) + "\n" +
                    ResetHint(quota == r.Short ? UiLabel.Hours : UiLabel.Days,quota);
            }
            else if (prefs.Hud && hoverRow > 0)
            {
                var r = hoverRow == 1 ? c : x;
                message = ui[hoverRow == 1 ? UiLabel.Projects : UiLabel.Sessions] +
                    "\n" + ResetHint(UiLabel.Hours,r.Short) + "\n" + ResetHint(UiLabel.Days,r.Week);
                if (r.Activity != DateTime.MinValue) message += "\n" + ui.Format(UiLabel.LastUse, r.Activity.ToLocalTime().ToString("g",ui.Culture));
            }
            if (help.GetToolTip(this) != message) help.SetToolTip(this,message);
        }
        string ActivityLabel(PetActivity state)
        {
            if (pause.Checked) return ui[UiLabel.Paused];
            return ui[StateLabel(state)];
        }
        static UiLabel StateLabel(PetActivity state)
        {
            return state == PetActivity.Waiting ? UiLabel.WaitingState : state == PetActivity.Receiving ? UiLabel.ReceivingState :
                state == PetActivity.Working ? UiLabel.WorkingState : UiLabel.IdleState;
        }
        static Reading PollSafely(Feed feed, DateTime now)
        {
            try { return feed.Poll(now); }
            catch (Exception e)
            {
                if (e is OutOfMemoryException || e is AccessViolationException) throw;
                // Keep the other feed alive. Exception messages may contain private paths.
                return new Reading { Fault = true };
            }
        }
        string QuotaHint(Reading r) { return ui[UiLabel.Hours] + " " + Quota(r.Short) + "  " + ui[UiLabel.Days] + " " + Quota(r.Week); }
        string Quota(Window w) { return w == null ? "—" : w.Used.ToString("0.#",ui.Culture) + "%"; }
        internal static Window HandQuota(Reading reading, DateTime now)
        {
            return Window.Fresh(reading.Short, reading.Captured, now) ?? Window.Fresh(reading.Week, reading.Captured, now);
        }
        Rectangle DrawHandQuota(Graphics g, Reading reading, DateTime now, int anchor, int top, bool left)
        {
            var quota = HandQuota(reading, now);
            if (quota == null) return Rectangle.Empty;
            string text = Quota(quota);
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.PreserveGraphicsClipping;
            Size size = TextRenderer.MeasureText(g, text, handFont, Size.Empty, flags);
            int width = size.Width + 6;
            var bounds = new Rectangle(left ? anchor - width : anchor, top, width, size.Height + 2);
            using (var background = new SolidBrush(Panel)) g.FillRectangle(background, bounds);
            TextRenderer.DrawText(g, text, handFont, bounds, left ? Alien.Orange : Alien.Green, flags);
            // Include the painted hand just inside the percentage.
            return Rectangle.FromLTRB(bounds.Left-(left ? 0 : 12),bounds.Top,bounds.Right+(left ? 12 : 0),bounds.Bottom);
        }
        string Summary(Reading r, bool claude)
        {
            if (!ready) return ui[UiLabel.Loading];
            if (r.Fault) return ui[UiLabel.Fault];
            if (r.Partial) return ui[UiLabel.Index];
            if (r.Tokens.HasValue) return ui.Format(claude ? UiLabel.ClaudeTokens : UiLabel.CodexTokens,
                r.Tokens.Value.ToString("N0",ui.Culture));
            return ui[r.Missing ? UiLabel.Missing : claude ? UiLabel.NoClaude : UiLabel.NoCodex];
        }
        static void Label(Graphics g, string text, Font font, Color color, Rectangle rect, bool right)
        {
            TextRenderer.DrawText(g, text, font, rect, color, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | (right ? TextFormatFlags.Right : TextFormatFlags.Left));
        }
        void Row(Graphics g, int y, string name, Color color, Reading r, bool claude)
        {
            using (var accent = new SolidBrush(color)) g.FillRectangle(accent, 10, y + 5, 3, 32);
            Label(g, name, head, color, new Rectangle(21,y,95,21), false);
            Label(g, Quota(r.Short), digits, Bright, new Rectangle(139,y,64,21), true);
            Label(g, Quota(r.Week), digits, Bright, new Rectangle(213,y,65,21), true);
            Label(g, Summary(r, claude), body, Muted, new Rectangle(21,y+20,255,19), false);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); var g = e.Graphics; var now = DateTime.UtcNow;
            int spriteX = (Width - 96)/2;
            bool cat = prefs.Mascot == "byte", camera = prefs.Mascot == "hal";
            bool departing = playStep > 0 && playStep < ExitFrame;
            bool ship = !cat && !camera && playStep > ExitFrame;
            bool vanished = playStep == ExitFrame || (!cat && playStep >= (camera ? 11 : 14) && departing);
            int depth = cat && departing ? Math.Max(0,playStep - 6)*12 : 0;
            int spriteY = clawOffset + depth;
            leftHandHit = rightHandHit = Rectangle.Empty;
            bubbleHit = Rectangle.Empty;
            if (!vanished)
            {
                if (cat && playStep > ExitFrame) Alien.DrawClaws(g,spriteX,clawOffset);
                var state = g.Save();
                if (depth > 0) g.SetClip(new Rectangle(0,0,Width,81), System.Drawing.Drawing2D.CombineMode.Intersect);
                if (!cat && !camera && departing && playStep > 7)
                    g.SetClip(new Rectangle(0,0,Width,(14-playStep)*12), System.Drawing.Drawing2D.CombineMode.Intersect);
                if (ship) Alien.DrawShip(g,spriteX,frame,c,x,now);
                else Alien.Draw(g,spriteX,spriteY,3,prefs.Animate ? frame : 0,c,x,now,pause.Checked,prefs.Mascot);
                if (playStep == 0 && !pause.Checked)
                {
                    bool waiting = c.State(now) == PetActivity.Waiting || x.State(now) == PetActivity.Waiting;
                    if (waiting || prefs.Animate)
                    {
                        int pose = prefs.Animate ? frame : 0;
                        if (!waiting && (now < leftNotice.CelebrateUntil || now < rightNotice.CelebrateUntil))
                            Alien.Celebrate(g,spriteX,pose,prefs.Mascot);
                        else Alien.DrawReaction(g,spriteX,0,3,pose,prefs.Mascot,c,x,now);
                        if (waiting) bubbleHit = Alien.BubbleBounds(spriteX,pose,c,x,now);
                    }
                }
                if (camera && departing) Alien.DrawFlare(g,spriteX,playStep);
                leftHandHit = DrawHandQuota(g,c,now,spriteX+15,64+spriteY,true);
                rightHandHit = DrawHandQuota(g,x,now,spriteX+81,64+spriteY,false);
                if (!pause.Checked && prefs.Animate && playStep == 0)
                {
                    if (now < leftNotice.RenewUntil) Alien.RenewHand(g,spriteX+11,63,frame,true);
                    if (now < rightNotice.RenewUntil) Alien.RenewHand(g,spriteX+84,63,frame,false);
                }
                g.Restore(state);
            }
            if (depth > 0)
            {
                g.FillRectangle(Brushes.DarkSlateGray, spriteX + 15, 81, 66, 6);
                g.FillRectangle(Brushes.Aquamarine, spriteX + 24, 81, 48, 2);
            }
            if (!prefs.Hud) return;
            using (var panel = new SolidBrush(Panel))
            {
                g.FillRectangle(panel,4,88,Width-8,Height-88); g.FillRectangle(panel,0,92,Width,Height-96);
            }
            Label(g, "D U O", head, Bright, new Rectangle(13,92,70,23), false);
            var combined = (PetActivity)Math.Max((int)c.State(now),(int)x.State(now));
            Label(g, ready ? ActivityLabel(combined) : ui[UiLabel.Local], small, Muted, new Rectangle(74,92,94,23), false);
            using (var pen = new Pen(Color.FromArgb(61,76,79)))
            { g.DrawLine(pen,12,118,Width-13,118); g.DrawLine(pen,21,176,Width-18,176); }
            Label(g,ui[UiLabel.QuotaUsed],small,Muted,new Rectangle(21,120,108,16),false);
            Label(g,ui[UiLabel.Hours],small,Muted,new Rectangle(140,120,63,16),true);
            Label(g,ui[UiLabel.Days],small,Muted,new Rectangle(215,120,63,16),true);
            Row(g,136,"Claude",Alien.Orange,c,true); Row(g,181,"Codex",Alien.Green,x,false);
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            closed = true; polling.Dispose(); animation.Dispose(); tray.Visible = false; tray.Dispose();
            ReleaseUpdate();
            presentation.Dispose();
            if (claudeWatch != null) claudeWatch.Dispose();
            if (codexWatch != null) codexWatch.Dispose();
            menu.Dispose(); help.Dispose(); petIcon.Dispose(); head.Dispose(); body.Dispose(); small.Dispose(); digits.Dispose(); handFont.Dispose();
            base.OnFormClosed(e);
        }
    }
}
