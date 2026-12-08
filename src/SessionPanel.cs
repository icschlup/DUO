using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Duo
{
    internal sealed partial class Desktop
    {
        const int SessionTop = 256, SessionRowHeight = 37;
        readonly ListBox sessionList = new ListBox();
        readonly Label sessionHeading = new Label(), sessionEmpty = new Label();
        string sessionPressed;
        DateTime panelClock;

        sealed class SessionRow
        {
            internal LocalSession Session;
            internal string Name, Status, Age;
            internal bool Waiting;
            public override string ToString() { return Name + " · " + Status + " · " + Age; }
        }
        void InitializeSessionPanel()
        {
            sessionHeading.SetBounds(12,232,273,22);
            sessionHeading.BackColor = sessionEmpty.BackColor = sessionList.BackColor = Panel;
            sessionHeading.ForeColor = sessionList.ForeColor = Bright;
            sessionHeading.Font = head;
            sessionEmpty.SetBounds(12,SessionTop,270,21);
            sessionEmpty.ForeColor = Muted; sessionEmpty.Font = body;
            sessionList.SetBounds(7,SessionTop,282,SessionRowHeight);
            sessionList.BorderStyle = BorderStyle.None; sessionList.IntegralHeight = false;
            sessionList.Font = body; sessionList.DrawMode = DrawMode.OwnerDrawFixed;
            sessionList.ItemHeight = SessionRowHeight;
            sessionList.DrawItem += DrawSessionRow;
            sessionList.MouseDown += delegate(object sender,MouseEventArgs e) {
                var item = SessionAt(e.Location);
                sessionPressed = e.Button == MouseButtons.Left && item != null ? item.Session.Key : null;
            };
            sessionList.MouseUp += delegate(object sender,MouseEventArgs e) {
                var item = SessionAt(e.Location);
                if (e.Button == MouseButtons.Left && item != null && item.Session.Key == sessionPressed)
                    OpenSession(item.Session,false);
                sessionPressed = null;
            };
            sessionList.KeyDown += delegate(object sender,KeyEventArgs e) {
                var item = sessionList.SelectedItem as SessionRow;
                if (e.KeyCode == Keys.Enter && item != null) {
                    e.SuppressKeyPress = true; OpenSession(item.Session,false);
                }
            };
            Controls.AddRange(new Control[]{sessionHeading,sessionEmpty,sessionList});
        }
        SessionRow SessionAt(Point point)
        {
            int index = sessionList.IndexFromPoint(point);
            return index == ListBox.NoMatches ? null : sessionList.Items[index] as SessionRow;
        }
        void DrawSessionRow(object sender,DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= sessionList.Items.Count) return;
            var row = (SessionRow)sessionList.Items[e.Index];
            var b = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var fill = new SolidBrush(selected ? Color.FromArgb(51,67,72) : Panel)) e.Graphics.FillRectangle(fill,b);
            var color = row.Session.Claude ? Alien.Orange : Alien.Green;
            Label(e.Graphics,row.Name,body,color,new Rectangle(b.X+5,b.Y,b.Width-116,19),false);
            Label(e.Graphics,row.Status,small,row.Waiting ? Color.Wheat : Bright,new Rectangle(b.Right-112,b.Y,106,19),true);
            Label(e.Graphics,row.Age,small,Muted,new Rectangle(b.X+5,b.Y+17,b.Width-12,18),false);
            if ((e.State & DrawItemState.Focus) != 0) e.DrawFocusRectangle();
        }
        void RefreshSessionPanel(DateTime now)
        {
            sessionHeading.Visible = prefs.Hud;
            if (!prefs.Hud) { sessionEmpty.Visible = sessionList.Visible = false; return; }
            // Freeze the snapshot while collection is paused, just like the token panel.
            if (!pause.Checked || panelClock == DateTime.MinValue) panelClock = now;
            var clock = panelClock;
            var rows = c.Sessions.Concat(x.Sessions)
                .Where(s => s.State(clock) != PetActivity.Idle)
                .OrderByDescending(s => s.State(clock) == PetActivity.Waiting)
                .ThenByDescending(s => s.LastActivity).ThenBy(s => s.Key,StringComparer.Ordinal)
                .Select(s => {
                    var age = clock - s.LastActivity;
                    return new SessionRow { Session = s, Waiting = s.State(clock) == PetActivity.Waiting,
                        Name = s.Provider + " · " + (s.Id == Guid.Empty ? "—" : s.Id.ToString("N").Substring(24)),
                        Status = ui[StateLabel(s.State(clock))], Age = ui.Format(UiLabel.LastSignal,
                            age.TotalMinutes < 1 ? ui[UiLabel.Now] : ui.Format(UiLabel.Minutes,(int)age.TotalMinutes)) +
                            (String.IsNullOrEmpty(s.Project) ? "" : "   ·   "+s.Project) };
                }).ToArray();
            if (sessionList.Items.Count != rows.Length || !sessionList.Items.Cast<SessionRow>().Zip(rows,
                (a,b) => a.Session.Key == b.Session.Key && a.ToString() == b.ToString()).All(same => same))
            {
                var selected = sessionList.SelectedItem as SessionRow;
                var first = sessionList.Items.Count == 0 || sessionList.TopIndex < 0 ? null : (SessionRow)sessionList.Items[sessionList.TopIndex];
                sessionList.BeginUpdate();
                try {
                    sessionList.Items.Clear(); sessionList.Items.AddRange(rows);
                    if (selected != null) sessionList.SelectedIndex = Array.FindIndex(rows,r => r.Session.Key == selected.Session.Key);
                    if (first != null && rows.Length > 0) sessionList.TopIndex = Math.Max(0,Array.FindIndex(rows,r => r.Session.Key == first.Session.Key));
                } finally { sessionList.EndUpdate(); }
            }
            sessionHeading.Text = ui[UiLabel.OngoingSessions] + " (" + rows.Length + ")";
            sessionList.AccessibleName = ui[UiLabel.OngoingSessions];
            sessionEmpty.Text = ui[!ready ? UiLabel.Loading : UiLabel.NoSessions];
            sessionList.Enabled = !pause.Checked;
            sessionList.Visible = rows.Length > 0; sessionEmpty.Visible = rows.Length == 0;
            sessionList.Height = Math.Max(1,Math.Min(3,rows.Length))*SessionRowHeight;
            int height = SessionTop + (rows.Length > 0 ? sessionList.Height : sessionEmpty.Height) + 6;
            if (ClientSize.Height != height) {
                ClientSize = new Size(296,height); if (Visible && !dragging) Clamp();
            }
        }
    }
}
