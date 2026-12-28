using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LongTimer
{
    public partial class MainForm : Form
    {
        AppState state;
        string path;
        bool quitting, loading = true, saveError;
        int ticks;
        NotifyIcon tray;
        System.Windows.Forms.Timer scheduler, fast;
        TabControl tabs = new WorkspaceTabs { Dock = DockStyle.Fill };
        Label pageTitle, selectedTitle;
        IntervalColumn leftTime, usedTime;
        TextBox lapName;
        DateTimePicker finishTime;
        Card timerHero;
        Form editor;
        Button newTimer, stopwatchLaunch;
        Control timerActions;
        CountdownTrack progressTrack;
        Label progressLabel;
        SoftButton units;
        ClockFace clockFace;
        Button watchToggle;
        Control durationFields, dateFields, weeklyFields, intervalFields, timeFields, onceFields;
        List<SideNav> navButtons = new List<SideNav>();
        DataGridView timerGrid, reminderGrid, historyGrid;
        Label detail, clock, utc, swLabel, footer, localDateLabel, clockOffset, calendarInfoLabel;
        TextBox timerName, reminderName;
        NumericUpDown days, hours, minutes, seconds, interval;
        DateTimePicker target, reminderDate, reminderTime;
        RadioButton durationRadio, dateRadio;
        ComboBox recurrence, weekday;
        Button toggle;
        ListBox lapList;
        Stopwatch watch = new Stopwatch();
        double watchBase;
        long lastLap;
        readonly List<TimerPopup> popups = new List<TimerPopup>();
        TimerPopup stopwatchPopup;
        bool startTray;
        bool closingLayout;
        readonly CancellationTokenSource lifetimeCts = new CancellationTokenSource();
        Label updateStatusLabel;
        Button checkUpdatesButton;
        bool checkingUpdates;

        public MainForm(bool trayStart, bool signInStart = false, bool openActivity = false)
        {
            signInLaunch = signInStart;
            startTray = trayStart;
            path = Path.Combine(Program.DataDir, "settings.xml");
            state = Program.Rendering ? DemoState() : Store.Load(path);
            string warning = Program.Rendering ? "" : Store.LastWarning;
            if (warning.Length > 0 && File.Exists(path))
                File.Copy(path, path + ".unreadable-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true);
            if (!Program.Rendering && warning.StartsWith("Recovered settings"))
            {
                string restored = path + ".restore";
                File.Copy(path + ".bak", restored, true);
                if (File.Exists(path))
                    File.Replace(restored, path, null);
                else
                    File.Move(restored, path);
            }
            watchBase = state.StopwatchMs;
            UI.ApplyTheme(state.ThemeMode, state.AccentArgb);
            Text = "Long Timer Desktop";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.Paper;
            ForeColor = UI.Green;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(1320, 880);
            MinimumSize = new Size(760, 565);
            StartPosition = FormStartPosition.CenterScreen;
            HandleCreated += (s, e) => UI.MatchTitleBar(this);
            try
            {
                Icon = new Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LongTimer.ico"));
            }
            catch { Icon = SystemIcons.Application; }
            footer = new Label { Dock = DockStyle.Bottom, Height = 32, TextAlign = ContentAlignment.MiddleLeft, Padding = Padding.Empty, ForeColor = UI.Muted, Font = new Font("Segoe UI", 9) };
            UI.SetTone(footer, LabelTone.Muted);
            var body = workspaceBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 16, 24, 8), BackColor = UI.Paper };
            UI.SetSurface(body, SurfaceRole.Paper);
            var heading = workspaceHeading = new Panel { Dock = DockStyle.Top, Height = 65, BackColor = UI.Paper };
            UI.SetSurface(heading, SurfaceRole.Paper);
            pageTitle = new Label { Text = "Timers", UseMnemonic = false, Font = new Font("Segoe UI", 25, FontStyle.Bold), AutoSize = true, Location = new Point(0, 6), ForeColor = UI.Green };
            UI.SetTone(pageTitle, LabelTone.Primary);
            heading.Controls.Add(pageTitle);
            newTimer = UI.Primary("+  New timer", (o, e) => OpenNewTimer());
            newTimer.AutoSize = false;
            newTimer.Size = new Size(148, 41);
            newTimer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            stopwatchLaunch = UI.Button("Open popup", (o, e) => ShowStopwatchPopup());
            stopwatchLaunch.AutoSize = false;
            stopwatchLaunch.Size = newTimer.Size;
            stopwatchLaunch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            heading.Controls.Add(newTimer);
            heading.Controls.Add(stopwatchLaunch);
            heading.Resize += (o, e) =>
            {
                newTimer.Location = new Point(heading.ClientSize.Width - newTimer.Width, 8);
                stopwatchLaunch.Location = new Point(heading.ClientSize.Width - stopwatchLaunch.Width, 8);
            };
            body.Controls.Add(tabs);
            body.Controls.Add(heading);
            body.Controls.Add(footer);
            Controls.Add(body);
            BuildTimers();
            BuildStopwatch();
            BuildReminders();
            BuildClocks();
            BuildHistory();
            BuildSettings();
            BuildNavigation();

            tray = new NotifyIcon { Icon = Icon, Text = "Long Timer — running in background", Visible = !Program.Rendering };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Open Long Timer", null, (s, e) => ShowMain());
            menu.Items.Add("Timer popups…", null, (s, e) => ChoosePopups());
            menu.Items.Add("Close timer popups", null, (s, e) => ClosePopups());
            menu.Items.Add("Stopwatch popup", null, (s, e) => ShowStopwatchPopup());
            menu.Items.Add("Add 5-minute timer", null, (s, e) => AddTimer("Quick timer", TimeSpan.FromMinutes(5), true));
            menu.Items.Add("Notifications", null, (s, e) =>
            {
                ShowMain();
                tabs.SelectedIndex = 4;
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit completely", null, (s, e) => ExitApp());
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += (s, e) => ShowMain();

            scheduler = new System.Windows.Forms.Timer { Interval = 1000 };
            scheduler.Tick += (s, e) => Tick();
            if (!Program.Rendering)
                scheduler.Start();
            fast = new System.Windows.Forms.Timer { Interval = 100 };
            fast.Tick += (s, e) => UpdateStopwatch();
            FormClosing += OnClosing;
            Resize += (s, e) =>
            {
                if (WindowState == FormWindowState.Minimized)
                {
                    Hide();
                    UpdateRate();
                }
                else
                {
                    ReflowTimerPage();
                }
            };
            VisibleChanged += (s, e) => UpdateRate();
            tabs.SelectedIndexChanged += (s, e) =>
            {
                UpdateRate();
                UpdateNavigation();
            };
            SystemEvents.SessionEnding += SessionEnding;
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            TopMost = state.Topmost;
            ApplyAwake();
            ApplyAppearance();
            loading = false;
            RefreshTimers();
            RefreshReminders();
            RefreshHistory();
            UpdateStopwatch();
            Tick();
            Shown += (s, e) =>
            {
                if (!Program.Rendering)
                    FitToWorkingArea();
                else
                {
                    using (var graphics = CreateGraphics())
                        layoutScale = Math.Max(1, graphics.DpiX / 96f);
                    ReflowTimerPage();
                }
                if (openActivity)
                    tabs.SelectedIndex = 4;
                if (startTray)
                    Hide();
                if (state.RestoreWindows && !Program.Rendering)
                    RestorePopupLayout();
                ApplyAppearance();
                StartStatusEvents();
                if (!Program.Rendering && !Program.Testing && state.CheckForUpdatesOnStartup)
                    _ = CheckForUpdatesAsync(false);
                if (warning.Length > 0)
                    MessageBox.Show(warning, "Long Timer recovery");
            };
        }

        static AppState DemoState()
        {
            var s = new AppState
            {
                ThemeMode = AppThemeMode.Light
            };
            var now = DateTime.UtcNow;

            var release = Countdown.Create("Q4 Platform Release", TimeSpan.FromDays(365), now);
            release.LeftTicks = TimeSpan.FromDays(102).Add(TimeSpan.FromHours(23)).Add(TimeSpan.FromMinutes(41)).Ticks;
            release.Start(now);
            release.SetActivities(new[]
            {
                new TimerActivity { Name = "API Freeze Review", StartUtc = now.AddHours(2), FinishUtc = now.AddHours(3) },
                new TimerActivity { Name = "Staging Load Test", StartUtc = now.AddHours(22), FinishUtc = now.AddHours(24) }
            }, now);
            s.Timers.Add(release);

            s.Timers.Add(Countdown.Create("Deep Work Sprint", TimeSpan.FromMinutes(25), now));

            var burnIn = Countdown.Create("Hardware Burn-In Run", TimeSpan.FromDays(14), now);
            burnIn.LeftTicks = TimeSpan.FromDays(8).Add(TimeSpan.FromHours(5)).Ticks;
            burnIn.Start(now);
            s.Timers.Add(burnIn);

            s.Reminders.Add(new Reminder { Name = "Ergonomic Break", Kind = "Interval", IntervalMinutes = 60, NextUtc = now.AddMinutes(42) });
            s.Reminders.Add(new Reminder { Name = "Weekly Sprint Planning", Kind = "Weekly", Weekday = 1, Hour = 9, NextUtc = now.AddDays(3) });
            s.Reminders.Add(new Reminder { Name = "Daily Backup Audit", Kind = "Daily", Hour = 8, Minute = 30, NextUtc = now.AddHours(10) });

            s.History.Add(new Notice { Title = "Timer finished", Message = "Deep Work Sprint", TimeUtc = now.AddHours(-1) });
            s.History.Add(new Notice { Title = "Reminder", Message = "Ergonomic Break", TimeUtc = now.AddMinutes(-20) });

            s.StopwatchMs = 842370;
            s.Laps.Add("001     +00:04:18.2     Total 00:04:18.2  |  Cold Startup");
            s.Laps.Add("002     +00:05:23.4     Total 00:09:41.6  |  Warm Cache Pass");
            s.Laps.Add("003     +00:04:20.7     Total 00:14:02.3  |  Full Index Build");
            return s;
        }

        protected override bool ShowWithoutActivation
        {
            get
            {
                return Program.Rendering || base.ShowWithoutActivation;
            }
        }
        void UpdateRate()
        {
            if (fast != null)
                fast.Enabled = watch.IsRunning && (stopwatchPopup != null || (Visible && tabs.SelectedIndex == 1));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowMessage)
                ShowMain();
            if (m.Msg == Program.ActivityMessage)
            {
                ShowMain();
                tabs.SelectedIndex = 4;
            }
            base.WndProc(ref m);
        }

        TabPage Page(string title)
        {
            var p = new TabPage(title) { BackColor = UI.Paper, Padding = new Padding(0) };
            tabs.TabPages.Add(p);
            return p;
        }
        void Guard(Action a)
        {
            try
            {
                a();
            }
            catch (Exception e) { MessageBox.Show(this, e.Message, "Long Timer", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        }

        void Save()
        {
            if (loading || Program.Rendering)
                return;
            state.StopwatchMs = ElapsedMs();
            try
            {
                Store.Save(path, state);
                saveError = false;
            }
            catch (Exception e) { if (!saveError) { saveError = true; MessageBox.Show("Could not save settings: " + e.Message, "Long Timer", MessageBoxButtons.OK, MessageBoxIcon.Warning); } }
        }

        public void ShowMain()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }
        void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !quitting)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            Cleanup();
        }
        void SessionEnding(object s, SessionEndingEventArgs e)
        {
            CaptureLayout();
            Save();
        }
        void ExitApp()
        {
            quitting = true;
            Close();
        }

        void Cleanup()
        {
            lifetimeCts.Cancel();
            lifetimeCts.Dispose();
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            notificationAudio.Dispose();
            CaptureLayout();
            closingLayout = true;
            editor.Dispose();
            Save();
            scheduler.Stop();
            fast.Stop();
            Native.SetThreadExecutionState(0x80000000);
            SystemEvents.SessionEnding -= SessionEnding;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            tray.Visible = false;
            tray.Dispose();
            ClosePopups();
            if (stopwatchPopup != null)
                stopwatchPopup.Close();
        }

        Countdown Selected()
        {
            if (timerGrid.SelectedRows.Count == 0)
                return null;
            string id = timerGrid.SelectedRows[0].Tag as string;
            return state.Timers.Find(t => t.Id == id);
        }

        void BuildNavigation()
        {
            var side = navigation = new Panel { Dock = DockStyle.Left, Width = 186, BackColor = UI.Navy };
            UI.SetSurface(side, SurfaceRole.Sidebar);
            var brand = navigationBrand = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = UI.Navy };
            UI.SetSurface(brand, SurfaceRole.Sidebar);
            brand.Paint += (s, e) => UI.Icon(e.Graphics, "Timers", new Rectangle(12, (brand.Height - 24) / 2, 24, 24), UI.BrightAccent);
            var logo = navigationTitle = new Label { Text = "Long Timer", ForeColor = UI.HeroBrightText, Font = new Font("Segoe UI", 13, FontStyle.Bold), AutoSize = false, AutoEllipsis = true, Location = new Point(43, 29) };
            UI.SetTone(logo, LabelTone.HeroTitle);
            brand.Controls.Add(logo);
            var links = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0), BackColor = UI.Navy };
            UI.SetSurface(links, SurfaceRole.Sidebar);
            string[] names = { "Timers", "Stopwatch", "Reminders", "Clock", "Activity", "Settings" };
            for (int i = 5; i >= 0; i--)
            {
                int index = i;
                var btn = new SideNav(names[i], names[i]);
                btn.Click += (s, e) => { tabs.SelectedIndex = index; };
                links.Controls.Add(btn);
                navButtons.Insert(0, btn);
            }
            var trackersNav = new SideNav("Trackers", "Trackers") { Dock = DockStyle.Bottom };
            trackersNav.Click += (s, e) => OpenTrackers();
            links.Controls.Add(trackersNav);
            side.Controls.Add(links);
            side.Controls.Add(brand);
            Controls.Add(side);
            UpdateNavigation();
        }

        void UpdateNavigation()
        {
            string[] titles = { "Timers", "Stopwatch", "Alarms & reminders", "Your clock", "Notification activity", "Settings" };
            int selected = Math.Max(0, tabs.SelectedIndex);
            pageTitle.Text = titles[selected];
            newTimer.Visible = selected == 0;
            stopwatchLaunch.Visible = selected == 1;
            for (int i = 0; i < navButtons.Count; i++)
            {
                navButtons[i].Selected = i == selected;
                navButtons[i].Invalidate();
            }
        }

        void BuildStopwatch()
        {
            var p = Page("Stopwatch");
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 238));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var hero = new TimerOverviewCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
            var caption = new Label { Text = "Elapsed time", Dock = DockStyle.Top, Height = 38, ForeColor = UI.HeroCaption, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            UI.SetTone(caption, LabelTone.HeroCaption);
            swLabel = new FittedClockLabel { Text = "00:00:00.0", Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 48), ForeColor = UI.BrightAccent, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
            UI.SetTone(swLabel, LabelTone.BrightAccent);
            hero.Controls.Add(swLabel);
            hero.Controls.Add(caption);
            grid.Controls.Add(hero, 0, 0);
            watchToggle = UI.Primary("Start stopwatch", (s, e) => ToggleStopwatch());
            var actions = UI.Row(watchToggle, UI.Button("Mark lap", (s, e) => MarkLap()),
             UI.Button("Reset", (s, e) =>
             {
                 watch.Reset();
                 watchBase = 0;
                 lastLap = 0;
                 state.Laps.Clear();
                 lapList.Items.Clear();
                 UpdateRate();
                 Save();
                 UpdateStopwatch();
             }));
            actions.Dock = DockStyle.Fill;
            actions.AutoSize = false;
            actions.WrapContents = true;
            actions.Margin = Padding.Empty;
            actions.Padding = new Padding(0, 8, 0, 0);
            foreach (Button button in actions.Controls)
                button.Padding = new Padding(10, 7, 10, 7);
            grid.Controls.Add(actions, 0, 1);
            EventHandler fitActions = (o, e) =>
            {
                int needed = actions.Controls.Cast<Control>().Sum(button => button.PreferredSize.Width + button.Margin.Horizontal);
                int line = actions.Controls.Cast<Control>().Max(button => button.PreferredSize.Height + button.Margin.Vertical);
                var height = actions.Padding.Vertical + line * (actions.ClientSize.Width >= needed ? 1 : 2) + 6;
                if (grid.RowStyles[1].Height != height)
                    grid.RowStyles[1].Height = height;
            };
            actions.SizeChanged += fitActions;
            watchToggle.TextChanged += fitActions;
            var card = UI.Card();
            card.Dock = DockStyle.Fill;
            var heading = new Panel { Dock = DockStyle.Top, Height = 47, BackColor = UI.CardBg };
            UI.SetSurface(heading, SurfaceRole.Card);
            var splits = UI.Label("Lap splits", 14);
            splits.Location = new Point(0, 6);
            heading.Controls.Add(splits);
            var export = UI.Button("Export laps", (s, e) =>
            {
                using (var d = new SaveFileDialog { Filter = "Text file|*.txt", FileName = "Stopwatch laps.txt" })
                    if (d.ShowDialog() == DialogResult.OK)
                        Guard(() => File.WriteAllLines(d.FileName, state.Laps));
            });
            export.Dock = DockStyle.Right;
            heading.Controls.Add(export);
            lapList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 12), HorizontalScrollbar = true, BorderStyle = BorderStyle.None, BackColor = UI.CardBg, ForeColor = UI.Green, ItemHeight = 42, DrawMode = DrawMode.OwnerDrawFixed };
            lapList.DrawItem += (s, e) =>
            {
                bool isSelected = (e.State & DrawItemState.Selected) != 0;
                Color bg = isSelected ? UI.SelectionBg : e.Index % 2 == 0 ? UI.CardBg : UI.CardAltBg;
                using (var brush = new SolidBrush(bg))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                if (e.Index >= 0)
                    TextRenderer.DrawText(e.Graphics, lapList.Items[e.Index].ToString(), lapList.Font, e.Bounds, isSelected ? UI.SelectionFg : UI.Green, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                e.DrawFocusRectangle();
            };
            lapList.Items.AddRange(state.Laps.ToArray());
            lastLap = PreviousLapMs();
            lapName = new TextBox { Width = 200, MaxLength = 60, AccessibleName = "Lap name", Margin = new Padding(6) };
            var names = UI.Row(UI.Label("Lap name", 10), lapName, UI.Button("Rename selected lap", (o, e) =>
            {
                int index = lapList.SelectedIndex;
                if (index < 0)
                    return;
                string named = WithLapName(state.Laps[index], lapName.Text);
                state.Laps[index] = named;
                lapList.Items[index] = named;
                lapName.Clear();
                Save();
            }));
            names.Dock = DockStyle.Top;
            card.Controls.Add(lapList);
            card.Controls.Add(names);
            card.Controls.Add(heading);
            grid.Controls.Add(card, 0, 2);
            p.Controls.Add(grid);
        }

        long PreviousLapMs()
        {
            if (state.Laps.Count == 0)
                return 0;
            string entry = state.Laps.Last().Split(new[] { "  |  " }, StringSplitOptions.None)[0];
            int index = entry.LastIndexOf("Total ", StringComparison.Ordinal);
            if (index < 0)
                return (long)watchBase;
            var parts = entry.Substring(index + 6).Split(':', '.');
            long hour, minute, second, tenth;
            if (parts.Length == 4 && long.TryParse(parts[0], out hour) && long.TryParse(parts[1], out minute) && long.TryParse(parts[2], out second) && long.TryParse(parts[3], out tenth))
                return ((hour * 60 + minute) * 60 + second) * 1000 + tenth * 100;
            return (long)watchBase;
        }

        static string WithLapName(string lap, string name)
        {
            const string separator = "  |  ";
            int position = lap.IndexOf(separator, StringComparison.Ordinal);
            string timing = position < 0 ? lap : lap.Substring(0, position);
            return String.IsNullOrWhiteSpace(name) ? timing : timing + separator + name.Trim();
        }

        double ElapsedMs()
        {
            return watchBase + watch.Elapsed.TotalMilliseconds;
        }
        static string FormatWatch(double ms)
        {
            var t = TimeSpan.FromMilliseconds(ms);
            return String.Format("{0:00}:{1:00}:{2:00}.{3}", (long)t.TotalHours, t.Minutes, t.Seconds, t.Milliseconds / 100);
        }

        void ToggleStopwatch()
        {
            if (watch.IsRunning)
                watch.Stop();
            else
                watch.Start();
            UpdateRate();
            Save();
            UpdateStopwatch();
        }

        void MarkLap()
        {
            if (!watch.IsRunning)
                return;
            long ms = (long)ElapsedMs();
            string lap = String.Format("{0:000}     +{1}     Total {2}", state.Laps.Count + 1, FormatWatch(ms - lastLap), FormatWatch(ms));
            lastLap = ms;
            lap = WithLapName(lap, lapName.Text);
            lapName.Clear();
            state.Laps.Add(lap);
            lapList.Items.Add(lap);
            Save();
            UpdateStopwatch();
        }

        StopwatchReading ReadStopwatch()
        {
            return new StopwatchReading(FormatWatch(ElapsedMs()), watch.IsRunning, state.Laps.Count);
        }

        void UpdateStopwatch()
        {
            if (swLabel != null)
                swLabel.Text = FormatWatch(ElapsedMs());
            if (watchToggle != null)
                watchToggle.Text = watch.IsRunning ? "Pause stopwatch" : ElapsedMs() > 0 ? "Resume stopwatch" : "Start stopwatch";
            if (stopwatchPopup != null)
                stopwatchPopup.RefreshStopwatch();
        }

        void ShowStopwatchPopup(bool restore = false)
        {
            if (stopwatchPopup != null)
            {
                stopwatchPopup.BringToFront();
                return;
            }
            var preset = (PopupLayout)Math.Max(0, Math.Min(2, state.StopwatchPopupStyle));
            var popup = new TimerPopup(ReadStopwatch, ToggleStopwatch, MarkLap, () => { ShowMain(); tabs.SelectedIndex = 1; }, preset);
            Rectangle area = Screen.FromControl(this).WorkingArea;
            popup.Location = Program.Rendering ? new Point(-20000, -20000) : new Point(area.Right - popup.Width - 16, area.Top + 16);
            if (restore && !Program.Rendering && state.StopwatchWindow != null)
                PositionPopup(popup, state.StopwatchWindow);
            stopwatchPopup = popup;
            popup.FormClosed += (sender, args) =>
            {
                stopwatchPopup = null;
                UpdateRate();
                if (!closingLayout)
                {
                    CaptureLayout();
                    Save();
                }
            };
            popup.LayoutChanged += (o, e) => { state.StopwatchPopupStyle = (int)popup.Preset; CaptureLayout(); Save(); };
            popup.Show();
            UpdateRate();
            if (!restore)
            {
                CaptureLayout();
                Save();
            }
        }

        Label reminderSummary, reminderHeading;
        Reminder editingReminder;
        Button saveReminder, cancelEdit;
        CheckBox fixedInterval;

        void BuildReminders()
        {
            var p = Page("Alarms & reminders");
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));
            var list = UI.Card();
            list.Dock = DockStyle.Fill;
            list.Margin = new Padding(0, 0, 16, 0);
            var heading = UI.Label("Your schedule", 15);
            heading.Dock = DockStyle.Top;
            heading.Height = 48;
            heading.AutoSize = false;
            reminderGrid = UI.Grid("Reminder", "Schedule", "Next (local time)", "Enabled");
            reminderGrid.Columns[0].FillWeight = 120;
            reminderGrid.Columns[1].FillWeight = 95;
            reminderGrid.Columns[2].FillWeight = 130;
            reminderGrid.Columns[3].FillWeight = 55;
            reminderGrid.SelectionChanged += (s, e) => UpdateReminderSummary();
            reminderGrid.CellDoubleClick += (o, e) => { if (e.RowIndex >= 0) BeginReminderEdit(); };
            var actions = UI.Row(
             UI.Button("Enable / disable", (s, e) => Guard(() =>
             {
                 var r = SelectedReminder();
                 if (r == null)
                     return;
                 if (!r.Enabled && r.NextUtc <= DateTime.UtcNow)
                 {
                     if (r.Kind == "Once")
                         throw new ArgumentException("Create a new one-time alarm with a future date.");
                     r.NextUtc = r.NextAfter(DateTime.UtcNow);
                 }
                 r.Enabled = !r.Enabled;
                 Save();
                 RefreshReminders();
             })),
             UI.Button("Remove", (s, e) =>
             {
                 var r = SelectedReminder();
                 if (r != null && MessageBox.Show("Delete this reminder?", "Long Timer", MessageBoxButtons.YesNo) == DialogResult.Yes)
                 {
                     if (r == editingReminder)
                         EndReminderEdit();
                     state.Reminders.Remove(r);
                     Save();
                     RefreshReminders();
                 }
             }));
            actions.Dock = DockStyle.Bottom;
            reminderSummary = new Label { Dock = DockStyle.Bottom, Height = 55, ForeColor = UI.Muted, Font = new Font("Segoe UI", 10), AutoEllipsis = true };
            UI.SetTone(reminderSummary, LabelTone.Muted);
            actions.Controls.Add(UI.Button("Edit", (o, e) => BeginReminderEdit()));
            list.Controls.Add(reminderGrid);
            list.Controls.Add(heading);
            list.Controls.Add(reminderSummary);
            list.Controls.Add(actions);

            var editorCard = UI.Card();
            editorCard.Dock = DockStyle.Fill;
            var form = UI.Stack();
            form.BackColor = UI.CardBg;
            UI.SetSurface(form, SurfaceRole.Card);
            form.Padding = new Padding(0);
            reminderHeading = UI.Label("New reminder", 17);
            form.Controls.Add(reminderHeading);
            reminderName = new TextBox { Text = "Take a break", MaxLength = 120, Font = new Font("Segoe UI", 11) };
            form.Controls.Add(UI.Field("Message", reminderName, 270));
            recurrence = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 11) };
            recurrence.Items.AddRange(new object[] { "Once", "Daily", "Weekdays", "Weekly", "Interval" });
            recurrence.SelectedIndex = 1;
            form.Controls.Add(UI.Field("Repeat", recurrence, 270));
            reminderTime = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = DateTime.Today.AddHours(9) };
            timeFields = UI.Field("Time of day (local)", reminderTime, 270);
            form.Controls.Add(timeFields);
            weekday = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            weekday.Items.AddRange(Enum.GetNames(typeof(DayOfWeek)));
            weekday.SelectedIndex = 1;
            weeklyFields = UI.Field("Day of the week", weekday, 270);
            form.Controls.Add(weeklyFields);
            interval = UI.Number(525600, 60, 270);
            interval.Minimum = 1;
            intervalFields = UI.Field("Every (minutes, 60 = hourly)", interval, 270);
            form.Controls.Add(intervalFields);
            reminderDate = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm:ss", Value = DateTime.Now.AddMinutes(5) };
            onceFields = UI.Field("Date & time (local)", reminderDate, 270);
            form.Controls.Add(onceFields);
            var add = UI.Primary("Schedule reminder", (s, e) => Guard(AddReminder));
            add.AutoSize = false;
            add.Size = new Size(270, 42);
            saveReminder = add;
            fixedInterval = new CheckBox { Text = "Keep original interval schedule", AutoSize = true, Checked = true };
            form.Controls.Add(fixedInterval);
            form.Controls.Add(add);
            cancelEdit = UI.Button("Cancel edit", (o, e) => EndReminderEdit());
            cancelEdit.Visible = false;
            form.Controls.Add(cancelEdit);
            recurrence.SelectedIndexChanged += (s, e) => UpdateReminderFields();
            UpdateReminderFields();
            editorCard.Controls.Add(form);
            layout.Controls.Add(list, 0, 0);
            layout.Controls.Add(editorCard, 1, 0);
            p.Controls.Add(layout);
        }

        void BeginReminderEdit()
        {
            var r = SelectedReminder();
            if (r == null)
                return;
            editingReminder = r;
            reminderHeading.Text = "Edit reminder";
            saveReminder.Text = "Save changes";
            cancelEdit.Visible = true;
            reminderName.Text = r.Name;
            recurrence.SelectedItem = r.Kind;
            interval.Value = r.IntervalMinutes;
            fixedInterval.Checked = r.FixedSchedule;
            weekday.SelectedIndex = r.Weekday;
            reminderTime.Value = DateTime.Today.AddHours(r.Hour).AddMinutes(r.Minute);
            if (r.Kind == "Once")
            {
                var local = r.NextUtc > DateTime.MinValue && r.NextUtc < DateTime.MaxValue
                    ? r.NextUtc.ToLocalTime()
                    : DateTime.Now.AddMinutes(5);
                if (local < reminderDate.MinDate || local > reminderDate.MaxDate)
                    local = DateTime.Now.AddMinutes(5);
                reminderDate.Value = local;
            }
            UpdateReminderFields();
            reminderName.Focus();
        }

        void EndReminderEdit()
        {
            editingReminder = null;
            reminderHeading.Text = "New reminder";
            saveReminder.Text = "Schedule reminder";
            cancelEdit.Visible = false;
            reminderName.Text = "Take a break";
            recurrence.SelectedItem = "Daily";
            fixedInterval.Checked = true;
        }

        void UpdateReminderSummary()
        {
            if (reminderSummary == null)
                return;
            var r = SelectedReminder();
            reminderSummary.Text = r == null ? "Select a reminder to see its next occurrence." :
             r.Enabled ? "Next up · " + r.NextUtc.ToLocalTime().ToString("dddd, dd MMM yyyy HH:mm") : "This reminder is disabled.";
        }

        void UpdateReminderFields()
        {
            string k = (string)recurrence.SelectedItem;
            weeklyFields.Visible = k == "Weekly";
            intervalFields.Visible = k == "Interval";
            fixedInterval.Visible = k == "Interval";
            timeFields.Visible = k == "Daily" || k == "Weekdays" || k == "Weekly";
            onceFields.Visible = k == "Once";
        }

        Reminder SelectedReminder()
        {
            return reminderGrid.SelectedRows.Count == 0 ? null : state.Reminders.Find(r => r.Id == (string)reminderGrid.SelectedRows[0].Tag);
        }

        void AddReminder()
        {
            if (editingReminder == null && state.Reminders.Count >= 1000)
                throw new ArgumentException("Please remove an old reminder first.");
            var r = new Reminder
            {
                Name = String.IsNullOrWhiteSpace(reminderName.Text) ? "Reminder" : reminderName.Text.Trim(),
                Kind = (string)recurrence.SelectedItem,
                Hour = reminderTime.Value.Hour,
                Minute = reminderTime.Value.Minute,
                Weekday = weekday.SelectedIndex,
                IntervalMinutes = (int)interval.Value
            };
            if (r.Kind == "Once")
            {
                DateTime local = DateTime.SpecifyKind(reminderDate.Value, DateTimeKind.Unspecified);
                if (TimeZoneInfo.Local.IsInvalidTime(local))
                    throw new ArgumentException("This local time does not exist due to daylight saving.");
                r.NextUtc = TimeZoneInfo.ConvertTimeToUtc(local);
                if (r.NextUtc <= DateTime.UtcNow)
                    throw new ArgumentException("Choose a future date for the alarm.");
            }
            else
                r.NextUtc = r.NextAfter(DateTime.UtcNow);
            r.FixedSchedule = fixedInterval.Checked;
            if (editingReminder != null)
            {
                int index = state.Reminders.IndexOf(editingReminder);
                if (index < 0)
                {
                    EndReminderEdit();
                    throw new ArgumentException("This reminder was removed.");
                }
                if (r.Kind == "Interval" && editingReminder.Kind == "Interval" && r.IntervalMinutes == editingReminder.IntervalMinutes)
                    r.NextUtc = editingReminder.NextUtc;
                r.Id = editingReminder.Id;
                r.Enabled = editingReminder.Enabled;
                state.Reminders[index] = r;
                EndReminderEdit();
            }
            else
                state.Reminders.Add(r);
            Save();
            RefreshReminders();
        }

        void RefreshReminders()
        {
            if (reminderGrid == null)
                return;
            string id = SelectedReminder() == null ? null : SelectedReminder().Id;
            reminderGrid.Rows.Clear();
            foreach (var r in state.Reminders)
            {
                string schedule = r.Kind == "Interval" ? "Every " + r.IntervalMinutes + " min" :
                 r.Kind == "Once" ? "Once" : r.Kind + " " + (r.Kind == "Weekly" ? ((DayOfWeek)r.Weekday) + " " : "") + r.Hour.ToString("00") + ":" + r.Minute.ToString("00");
                int i = reminderGrid.Rows.Add(r.Name, schedule, r.Enabled ? r.NextUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "—", r.Enabled ? "Yes" : "No");
                reminderGrid.Rows[i].Tag = r.Id;
                if (r.Id == id)
                    reminderGrid.Rows[i].Selected = true;
            }
            if (reminderGrid.Rows.Count > 0)
            {
                var row = reminderGrid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => (string)r.Tag == id) ?? reminderGrid.Rows[0];
                reminderGrid.CurrentCell = row.Cells[0];
                row.Selected = true;
            }
            UpdateReminderSummary();
        }

        void BuildClocks()
        {
            var page = Page("Clock");
            var layout = new TableLayoutPanel { Dock = DockStyle.Top, Height = 464, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 154));
            var analog = UI.Card();
            analog.Dock = DockStyle.Fill;
            analog.Margin = new Padding(0, 0, 16, 14);
            var cap = UI.Label("Analog clock", 12);
            cap.Dock = DockStyle.Top;
            cap.Height = 29;
            cap.AutoSize = false;
            var zone = clockOffset = UI.Label("", 10);
            zone.AccessibleDescription = TimeZoneInfo.Local.DisplayName;
            zone.Dock = DockStyle.Bottom;
            zone.Height = 28;
            zone.AutoSize = false;
            zone.TextAlign = ContentAlignment.MiddleCenter;
            zone.AutoEllipsis = true;
            var clockArea = new Panel { Dock = DockStyle.Fill, BackColor = UI.CardBg };
            UI.SetSurface(clockArea, SurfaceRole.Card);
            clockFace = new ClockFace();
            clockArea.Controls.Add(clockFace);
            clockArea.Resize += (s, e) =>
            {
                int size = Math.Max(1, Math.Min(clockArea.Width, clockArea.Height) - 14);
                clockFace.Bounds = new Rectangle((clockArea.Width - size) / 2, (clockArea.Height - size) / 2, size, size);
            };
            analog.Controls.Add(clockArea);
            analog.Controls.Add(cap);
            analog.Controls.Add(zone);

            var digital = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = new Padding(0, 0, 0, 14) };
            digital.RowStyles.Add(new RowStyle(SizeType.Percent, 61));
            digital.RowStyles.Add(new RowStyle(SizeType.Percent, 39));
            var local = new TimerOverviewCard { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            var localCap = new Label { Text = "Local time", Dock = DockStyle.Top, Height = 24, ForeColor = UI.HeroCaption, BackColor = Color.Transparent, Font = new Font("Segoe UI", 11) };
            UI.SetTone(localCap, LabelTone.HeroCaption);
            clock = new FittedClockLabel { Dock = DockStyle.Fill, Font = new Font("Segoe UI Semibold", 35), ForeColor = UI.BrightAccent, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
            UI.SetTone(clock, LabelTone.BrightAccent);
            localDateLabel = new Label { Dock = DockStyle.Bottom, Height = 27, Font = new Font("Segoe UI", 11), ForeColor = UI.HeroCaption, BackColor = Color.Transparent, AutoEllipsis = true };
            UI.SetTone(localDateLabel, LabelTone.HeroCaption);
            local.Controls.Add(clock);
            local.Controls.Add(localDateLabel);
            local.Controls.Add(localCap);
            digital.Controls.Add(local, 0, 0);
            var universal = UI.Card();
            universal.Dock = DockStyle.Fill;
            universal.Margin = Padding.Empty;
            var utcCap = UI.Label("UTC", 10);
            utcCap.Dock = DockStyle.Top;
            utcCap.Height = 32;
            utcCap.AutoSize = false;
            utcCap.TextAlign = ContentAlignment.MiddleLeft;
            utc = new FittedClockLabel { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI Semibold", 23), ForeColor = UI.Green };
            UI.SetTone(utc, LabelTone.Primary);
            universal.Controls.Add(utc);
            universal.Controls.Add(utcCap);
            digital.Controls.Add(universal, 0, 1);

            var calendar = UI.Card();
            calendar.Dock = DockStyle.Fill;
            calendar.Margin = Padding.Empty;
            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);
            stack.AutoScroll = false;
            calendarInfoLabel = UI.Label("Week " + IsoWeek(DateTime.Now) + " · Day " + DateTime.Now.DayOfYear + " of the year", 13);
            stack.Controls.Add(calendarInfoLabel);
            stack.Controls.Add(UI.Row(
             UI.Button("Windows Clock", (s, e) => Guard(() => Process.Start(new ProcessStartInfo("ms-clock:") { UseShellExecute = true }))),
             UI.Button("Date & time settings", (s, e) => Guard(() => Process.Start(new ProcessStartInfo("ms-settings:dateandtime") { UseShellExecute = true })))));
            calendar.Controls.Add(stack);
            layout.Controls.Add(analog, 0, 0);
            layout.Controls.Add(digital, 1, 0);
            layout.Controls.Add(calendar, 0, 1);
            layout.SetColumnSpan(calendar, 2);
            page.Controls.Add(layout);
            page.Resize += (s, e) =>
            {
                using (var graphics = page.CreateGraphics())
                    layout.Height = Math.Min(page.ClientSize.Height, (int)Math.Round(464 * graphics.DpiY / 96));
            };
        }

        static int IsoWeek(DateTime d)
        {
            var day = CultureInfo.InvariantCulture.Calendar.GetDayOfWeek(d);
            if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
                d = d.AddDays(3);
            return CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        }

        readonly int[] snoozeMinutes = { 5, 10, 15, 30, 60 };
        ComboBox historySnooze;
        readonly Label snoozeFeedback = UI.Label("", 9);

        void BuildHistory()
        {
            var p = Page("Notifications");
            var card = UI.Card();
            card.Dock = DockStyle.Fill;
            historyGrid = UI.Grid("Time", "Title", "Message");
            historyGrid.Columns[0].FillWeight = 70;
            historyGrid.Columns[1].FillWeight = 75;
            historyGrid.Columns[2].FillWeight = 180;
            historySnooze = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 86, AccessibleName = "Snooze duration" };
            foreach (int minutes in snoozeMinutes)
                historySnooze.Items.Add(minutes + " min");
            historySnooze.SelectedIndex = 0;
            var snooze = UI.Button("Snooze selected", (s, e) =>
            {
                var item = historyGrid.SelectedRows.Count == 0 ? null : historyGrid.SelectedRows[0].Tag as Notice;
                if (item != null)
                {
                    Snooze(item.Title, item.Message, snoozeMinutes[historySnooze.SelectedIndex]);
                    snoozeFeedback.Text = "Snoozed for " + historySnooze.SelectedItem;
                }
            });
            historyGrid.SelectionChanged += (s, e) => { snooze.Enabled = historyGrid.SelectedRows.Count > 0; snoozeFeedback.Text = ""; };
            var row = UI.Row(historySnooze, snooze, UI.Button("Test notification", (s, e) => TestWindowsNotification()), snoozeFeedback);
            row.Dock = DockStyle.Bottom;
            card.Controls.Add(historyGrid);
            card.Controls.Add(row);
            p.Controls.Add(card);
        }

        void RefreshHistory()
        {
            if (historyGrid == null)
                return;
            historyGrid.Rows.Clear();
            foreach (var n in state.History.AsEnumerable().Reverse())
            {
                int row = historyGrid.Rows.Add(n.TimeUtc.ToLocalTime().ToString("g"), n.Title, n.Message);
                historyGrid.Rows[row].Tag = n;
            }
        }

        void TestWindowsNotification()
        {
            bool sent = WindowsNotice.TryShow("Long Timer", "Windows notifications are ready.");
            snoozeFeedback.Text = sent ? "Test sent to Windows." : "Check Windows notification settings for Long Timer.";
        }

        async Task CheckForUpdatesAsync(bool interactive)
        {
            if (checkingUpdates || IsDisposed || lifetimeCts.IsCancellationRequested)
                return;

            checkingUpdates = true;
            if (checkUpdatesButton != null && !checkUpdatesButton.IsDisposed)
                checkUpdatesButton.Enabled = false;
            if (interactive && updateStatusLabel != null && !updateStatusLabel.IsDisposed)
                updateStatusLabel.Text = "Checking for updates...";

            try
            {
                string currentVersion = UpdateChecker.GetCurrentVersion(typeof(MainForm).Assembly);
                string repositoryUrl = UpdateChecker.GetRepositoryUrl(typeof(MainForm).Assembly);
                var result = await UpdateChecker.CheckLatestAsync(currentVersion, repositoryUrl, lifetimeCts.Token);
                if (IsDisposed || lifetimeCts.IsCancellationRequested)
                    return;

                if (updateStatusLabel != null && !updateStatusLabel.IsDisposed)
                    updateStatusLabel.Text = result.Message;

                if (result.Status == UpdateCheckStatus.UpdateAvailable)
                {
                    if (interactive)
                    {
                        var answer = MessageBox.Show(
                            this,
                            "Long Timer " + result.ReleaseTag + " is available (installed: v" + result.CurrentVersion + ").\n\nOpen the official GitHub Releases page to download the updated installer?",
                            "Update available",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (answer == DialogResult.Yes && UpdateChecker.IsTrustedReleaseUrl(result.ReleaseUrl, result.ReleaseUrl.Split('/')[3], result.ReleaseUrl.Split('/')[4]))
                            Guard(() => Process.Start(new ProcessStartInfo(result.ReleaseUrl) { UseShellExecute = true }));
                    }
                    else
                    {
                        Notify("Update available", "Long Timer " + result.ReleaseTag + " is available on GitHub Releases.", quiet: true);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                checkingUpdates = false;
                if (!IsDisposed && checkUpdatesButton != null && !checkUpdatesButton.IsDisposed)
                    checkUpdatesButton.Enabled = true;
            }
        }

        void Setting(FlowLayoutPanel p, string title, bool value, Action<bool> change)
        {
            var c = new ToggleCheck { Text = title, Checked = value, BackColor = UI.CardBg, Margin = new Padding(0, 0, 0, 2) };
            c.CheckedChanged += (s, e) =>
            {
                if (loading)
                    return;
                Guard(() =>
                {
                    change(c.Checked);
                    Save();
                });
            };
            p.Controls.Add(c);
        }

        void BuildSettings()
        {
            var p = Page("Settings");
            var card = UI.Card();
            card.Dock = DockStyle.Fill;
            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);
            stack.Controls.Add(UI.Label("App & window", 16));
            Setting(stack, "Launch at Windows sign-in (starts quietly in the tray)", StartupEnabled(), v => SetStartup(v));
            Setting(stack, "Restore open popups and their positions at startup", state.RestoreWindows, v =>
            {
                state.RestoreWindows = v;
                CaptureLayout();
            });
            Setting(stack, "Keep the main window always on top", state.Topmost, v =>
            {
                state.Topmost = v;
                TopMost = v;
            });
            stack.Controls.Add(UI.Label("Notifications", 16));
            Setting(stack, "Play notification sounds", state.Sound, v => state.Sound = v);
            AddSoundPreference(stack, "Timer and reminder sound", state.AlertSound, v => state.AlertSound = v);
            AddSoundPreference(stack, "Status update sound", state.StatusUpdateSound, v => state.StatusUpdateSound = v);
            Setting(stack, "Show Windows notifications", state.WindowsNotifications, v => state.WindowsNotifications = v);
            AddAppearance(stack);
            stack.Controls.Add(UI.Label("Power & activity", 16));
            Setting(stack, "Keep computer awake while Long Timer is running", state.KeepAwake, v =>
            {
                state.KeepAwake = v;
                ApplyAwake();
            });
            Setting(stack, "Also keep the display awake (requires keep computer awake)", state.KeepDisplay, v =>
            {
                state.KeepDisplay = v;
                ApplyAwake();
            });
            AddSettingsNote(stack, "Closing the window keeps Long Timer running in the tray. Use Exit completely to stop it.");
            AddSettingsNote(stack, "While Windows sleeps, alerts wait until the app resumes. Keep-awake prevents idle sleep.");
            stack.Controls.Add(UI.Label("Updates", 16));
            Setting(stack, "Check for updates at startup (optional; stays completely offline when off)", state.CheckForUpdatesOnStartup, v => state.CheckForUpdatesOnStartup = v);
            checkUpdatesButton = UI.Button("Check for updates", async (s, e) => await CheckForUpdatesAsync(true));
            updateStatusLabel = UI.Label("Installed version " + UpdateChecker.GetCurrentVersion(typeof(MainForm).Assembly), 9);
            stack.Controls.Add(UI.Row(checkUpdatesButton, updateStatusLabel));
            AddSettingsNote(stack, "Long Timer never downloads or installs updates automatically. When a newer release is found, you choose whether to open GitHub Releases.");
            stack.Controls.Add(UI.Label("Your data", 16));
            stack.Controls.Add(UI.Row(
             UI.Button("Export backup", (s, e) =>
             {
                 using (var d = new SaveFileDialog { Filter = "Long Timer backup|*.xml", FileName = "Long Timer backup.xml" })
                     if (d.ShowDialog() == DialogResult.OK)
                         Guard(() =>
                         {
                             Save();
                             Store.Save(d.FileName, state);
                         });
             }),
             UI.Button("Import backup", (s, e) =>
             {
                 using (var d = new OpenFileDialog { Filter = "Long Timer backup|*.xml" })
                     if (d.ShowDialog() == DialogResult.OK)
                         Guard(() =>
                         {
                             var imported = Store.Import(d.FileName);
                             if (MessageBox.Show("Replace timers, reminders and settings with this backup?", "Import", MessageBoxButtons.YesNo) != DialogResult.Yes)
                                 return;
                             ClosePopups();
                             if (stopwatchPopup != null)
                                 stopwatchPopup.Close();
                             state = imported;
                             EndReminderEdit();
                             watch.Reset();
                             watchBase = state.StopwatchMs;
                             lastLap = PreviousLapMs();
                             lapList.Items.Clear();
                             lapList.Items.AddRange(state.Laps.ToArray());
                             loading = true;
                             var oldSettings = tabs.TabPages[5];
                             tabs.TabPages.RemoveAt(5);
                             BuildSettings();
                             tabs.SelectedIndex = 5;
                             UpdateNavigation();
                             BeginInvoke((Action)oldSettings.Dispose);
                             loading = false;
                             TopMost = state.Topmost;
                             ApplyAppearance();
                             ApplyAwake();
                             Save();
                             RefreshTimers();
                             RefreshReminders();
                             RefreshHistory();
                             UpdateStopwatch();
                             UpdateRate();
                         });
             }),
             UI.Button("Open data folder", (s, e) => Guard(() =>
             {
                 Directory.CreateDirectory(Program.DataDir);
                 Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Program.DataDir + "\"") { UseShellExecute = true });
             })),
             UI.Button("Exit completely", (s, e) => ExitApp())));
            AddSettingsNote(stack, Program.DataDir);
            card.Controls.Add(stack);
            p.Controls.Add(card);
        }

        void AddSettingsNote(FlowLayoutPanel stack, string text)
        {
            var note = UI.Label(text, 9);
            EventHandler fit = (o, e) => note.MaximumSize = new Size(Math.Max(160, stack.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 16), 0);
            stack.ClientSizeChanged += fit;
            fit(null, EventArgs.Empty);
            stack.Controls.Add(note);
        }

        string StartupCommand()
        {
            return "\"" + Application.ExecutablePath + "\" --tray --sign-in";
        }

        bool StartupEnabled()
        {
            if (Program.Rendering)
                return false;
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                var command = key == null ? null : key.GetValue("LongTimerDesktop") as string;
                return String.Equals(command, StartupCommand(), StringComparison.OrdinalIgnoreCase) ||
                 String.Equals(command, "\"" + Application.ExecutablePath + "\" --tray", StringComparison.OrdinalIgnoreCase);
            }
        }

        void SetStartup(bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (enabled)
                    key.SetValue("LongTimerDesktop", StartupCommand());
                else
                    key.DeleteValue("LongTimerDesktop", false);
            }
        }

        void ApplyAwake()
        {
            if (Program.Rendering)
                return;
            uint flags = 0x80000000;
            if (state.KeepAwake)
            {
                flags |= 1;
                if (state.KeepDisplay)
                    flags |= 2;
            }
            Native.SetThreadExecutionState(flags);
        }

        void Tick()
        {
            Tick(false);
        }

        void Tick(bool waking)
        {
            DateTime now = DateTime.UtcNow;
            var zone = TimeZoneInfo.Local;
            bool changed = false;
            var notices = new List<Notice>();
            foreach (var timer in state.Timers)
            {
                timer.CollectActivityNotices(now, notices);
                if (timer.CheckDue(now))
                {
                    changed = true;
                    notices.Add(new Notice { Title = "Timer finished", Message = timer.Name, Sound = timer.FinishSound });
                }
                bool started;
                if (timer.AdvanceSchedule(now, zone, out started))
                    changed = true;
                if (started)
                    timer.CollectActivityNotices(now, notices);
                if (started && timer.Repeat.NotifyAtStart)
                    notices.Add(new Notice { Title = "Scheduled timer started", Message = timer.Name });
                int breakAt = timer.TakeDueBreak(now);
                if (breakAt > 0)
                    notices.Add(new Notice { Title = "Break reminder", Message = timer.Name + " · " + BreakReminder.OffsetText(breakAt) + " after start" });
            }
            foreach (var r in state.Reminders.ToArray())
            {
                if (r.Enabled && r.NextUtc <= now)
                {
                    changed = true;
                    notices.Add(new Notice { Title = r.Kind == "Once" ? "Alarm" : "Reminder", Message = r.Name });
                    if (r.Kind == "Once")
                    {
                        if (editingReminder == r)
                            EndReminderEdit();
                        state.Reminders.Remove(r);
                    }
                    else
                        r.NextUtc = r.NextDelivery(now);
                }
            }
            foreach (var t in state.Timers)
                t.CollectTimerNotices(now, notices);
            state.TakeDueSnoozes(now, notices);
            var statuses = new List<Notice>();
            if (!Program.Rendering)
                foreach (var t in state.Timers)
                {
                    bool scheduled = t.TakeScheduledStatus(now, zone);
                    bool wake = waking && t.StatusOnWake && t.CanReport(now);
                    if (wake || scheduled)
                        statuses.Add(NewStatus(t, now, wake ? "Timer status · wake" : "Timer status"));
                }
            if (changed || notices.Count > 0)
            {
                Save();
                RefreshReminders();
                foreach (var n in notices)
                    Notify(n.Title, n.Message, sound: n.Sound);
            }
            ShowStatusNotices(statuses);
            if (Visible && tabs.SelectedIndex == 0)
                UpdateTimers();
            if (Visible && tabs.SelectedIndex == 3)
                clockFace.Invalidate();
            RefreshPopups();
            var localNow = DateTime.Now;
            clock.Text = localNow.ToString("HH:mm:ss");
            localDateLabel.Text = localNow.ToString("dddd, dd MMMM yyyy");
            clockOffset.Text = "UTC" + new DateTimeOffset(localNow).ToString("zzz");
            utc.Text = localNow.ToUniversalTime().ToString("HH:mm:ss");
            if (calendarInfoLabel != null)
                calendarInfoLabel.Text = "Week " + IsoWeek(localNow) + " · Day " + localNow.DayOfYear + " of the year";
            footer.Text = String.Format("{0} running   ·   {1} reminders enabled{2}", state.Timers.Count(t => t.Running), state.Reminders.Count(r => r.Enabled), state.KeepAwake ? "   ·   Keep-awake on" : "");
            if (++ticks % 15 == 0 && watch.IsRunning)
                Save();
        }

        void Notify(string title, string message, bool quiet = false, NotificationSound sound = NotificationSound.AppDefault)
        {
            state.History.Add(new Notice { Title = title, Message = message, TimeUtc = DateTime.UtcNow });
            if (state.History.Count > 200)
                state.History.RemoveAt(0);
            Save();
            RefreshHistory();
            if (Program.Rendering)
                return;
            if (state.Sound && !quiet)
                notificationAudio.Play(sound == NotificationSound.AppDefault ? state.AlertSound : sound);
            if (state.WindowsNotifications)
                WindowsNotice.TryShow(title, message);
        }

        void Snooze(string title, string message, int minutes)
        {
            state.QueueSnooze(title, message, minutes, DateTime.UtcNow);
            Save();
        }

        void ChoosePopups()
        {
            if (state.Timers.Count == 0)
            {
                ShowMain();
                tabs.SelectedIndex = 0;
                return;
            }
            var picked = state.PopupTimerIds.Where(id => state.Timers.Any(t => t.Id == id)).ToList();
            if (!state.PopupConfigured && Selected() != null)
                picked.Add(Selected().Id);
            using (var picker = new PopupPicker(state.Timers, picked, state.SeparatePopups, CurrentPopupStyle(), state.PopupOpacity, state.PopupClickThrough))
            {
                picker.TopMost = popups.Count > 0;
                if (!Visible)
                    picker.StartPosition = FormStartPosition.CenterScreen;
                var answer = Visible ? picker.ShowDialog(this) : picker.ShowDialog();
                if (answer == DialogResult.OK)
                {
                    state.PopupStyle = (int)picker.LayoutChoice;
                    state.PopupOpacity = picker.OpacityPercent;
                    state.PopupClickThrough = picker.ClickThrough;
                    ShowPopups(picker.SelectedIds, picker.Separate);
                }
            }
        }

        void ClosePopups()
        {
            foreach (var popup in popups.ToArray())
                popup.Close();
        }

        void RefreshPopups()
        {
            if (popups.Count == 0)
                return;
            var items = state.Timers.ToDictionary(t => t.Id);
            foreach (var popup in popups.ToArray())
                popup.RefreshTimers(items, DateTime.UtcNow);
        }

        void PopupAction(string id, bool add)
        {
            var timer = state.Timers.Find(t => t.Id == id);
            if (timer == null)
            {
                RefreshPopups();
                return;
            }
            Guard(() =>
            {
                var now = DateTime.UtcNow;
                if (add)
                    timer.Extend(TimeSpan.FromMinutes(5), now);
                else if (timer.Running)
                    timer.Pause(now);
                else
                    timer.Start(now);
                Save();
                UpdateTimers();
                RefreshPopups();
            });
        }

        void ShowPopups(List<string> ids, bool separate, bool restore = false)
        {
            var previous = state.OpenWindows.ToList();
            closingLayout = true;
            ClosePopups();
            closingLayout = false;
            var selected = new HashSet<string>(ids);
            var items = state.Timers.Where(t => selected.Contains(t.Id)).ToList();
            state.PopupTimerIds = items.Select(t => t.Id).ToList();
            state.SeparatePopups = separate;
            state.PopupConfigured = true;
            if (items.Count == 0)
            {
                CaptureLayout();
                Save();
                return;
            }
            var groups = separate ? items.Select(t => new List<Countdown> { t }).ToList() : new List<List<Countdown>> { items };
            Rectangle workArea = Screen.FromControl(this).WorkingArea;
            int index = 0;
            foreach (var group in groups)
            {
                var match = previous.FirstOrDefault(place => place.Key == WindowKey(group.Select(t => t.Id), separate));
                PopupLayout preset = CurrentPopupStyle();
                if (restore && match != null)
                    TryRestorePopupStyle(match.Style, ref preset);
                var popup = new TimerPopup(group, id => PopupAction(id, false), id => PopupAction(id, true), () => { ShowMain(); tabs.SelectedIndex = 0; }, preset, state.PopupOpacity, state.PopupClickThrough);
                popup.FormClosed += (sender, args) => { popups.Remove(popup); if (!closingLayout) { CaptureLayout(); Save(); } };
                int rows = Math.Max(1, (workArea.Height - 16) / (popup.Height + 8));
                int columns = Math.Max(1, (workArea.Width - 16) / (popup.Width + 8));
                int slot = index % (rows * columns);
                int offset = (index / (rows * columns) % 5) * 12;
                int x = workArea.Right - 12 - popup.Width - (slot / rows) * (popup.Width + 8) - offset;
                int y = workArea.Bottom - 12 - popup.Height - (slot % rows) * (popup.Height + 8) - offset;
                popup.Location = Program.Rendering ? new Point(-20000, -20000) : new Point(Math.Max(workArea.Left, x), Math.Max(workArea.Top, y));
                if (match != null && !Program.Rendering)
                    PositionPopup(popup, match);
                popups.Add(popup);
                popup.Show();
                popup.LayoutChanged += (o, e) => { CaptureLayout(); Save(); };
                index++;
            }
            if (!restore)
            {
                CaptureLayout();
                Save();
            }
        }

        PopupLayout CurrentPopupStyle()
        {
            return (PopupLayout)Math.Max(0, Math.Min(2, state.PopupStyle));
        }

        static void TryRestorePopupStyle(string saved, ref PopupLayout preset)
        {
            if (String.IsNullOrEmpty(saved))
                return;
            int divider = saved.LastIndexOf(' ');
            PopupLayout parsed;
            if (Enum.TryParse(saved.Substring(divider + 1), out parsed) && Enum.IsDefined(typeof(PopupLayout), parsed))
                preset = parsed;
        }

        static string WindowKey(IEnumerable<string> ids, bool separate)
        {
            return separate ? ids.First() : "combined";
        }

        void CaptureLayout()
        {
            if (closingLayout)
                return;
            var windows = new List<PopupPlace>();
            foreach (var w in popups)
            {
                var ids = w.Ids.ToList();
                if (ids.Count == 0)
                    continue;
                var place = CapturePopup(w);
                place.Ids = ids;
                place.Key = WindowKey(ids, state.SeparatePopups);
                windows.Add(place);
            }
            state.OpenWindows = windows;
            state.StopwatchWindow = stopwatchPopup == null ? null : CapturePopup(stopwatchPopup);
        }

        static PopupPlace CapturePopup(TimerPopup popup)
        {
            var bounds = popup.Bounds;
            var screen = Screen.FromRectangle(bounds);
            return new PopupPlace
            {
                Monitor = screen.DeviceName,
                Style = popup.Preset.ToString(),
                X = bounds.X - screen.WorkingArea.X,
                Y = bounds.Y - screen.WorkingArea.Y,
                Width = bounds.Width,
                Height = bounds.Height
            };
        }

        static Rectangle RestoredBounds(PopupPlace p, Rectangle area, Size minimum)
        {
            int w = Math.Min(area.Width, Math.Max(minimum.Width, p.Width)), h = Math.Min(area.Height, Math.Max(minimum.Height, p.Height));
            return new Rectangle(area.X + Math.Max(0, Math.Min(area.Width - w, p.X)), area.Y + Math.Max(0, Math.Min(area.Height - h, p.Y)), w, h);
        }

        static void PositionPopup(TimerPopup window, PopupPlace place)
        {
            var screen = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == place.Monitor) ?? Screen.PrimaryScreen;
            var bounds = new PopupPlace { X = place.X, Y = place.Y, Width = window.Width, Height = window.Height };
            window.MoveToPresetPosition(RestoredBounds(bounds, screen.WorkingArea, Size.Empty).Location);
        }

        void RestorePopupLayout()
        {
            var saved = state.PopupTimerIds.ToList();
            var open = state.OpenWindows.SelectMany(p => p.Ids).Distinct().ToList();
            var stopwatch = state.StopwatchWindow;
            if (open.Count > 0)
            {
                ShowPopups(open, state.SeparatePopups, true);
                state.PopupTimerIds = saved;
            }
            if (stopwatch != null)
                ShowStopwatchPopup(true);
            CaptureLayout();
            Save();
        }
    }
}
