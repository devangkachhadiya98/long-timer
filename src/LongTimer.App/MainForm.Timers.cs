using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    public partial class MainForm
    {
        static readonly string[] timeViews = { "Overview", "Calendar", "Total days", "Total hours" };
        List<TimerActivity> draftActivities = new List<TimerActivity>();
        List<int> draftBreaks = new List<int>();
        Button draftActivityButton, draftBreakButton;
        Panel activityStrip;
        Label firstActivity, secondActivity;
        int activityLines;
        Panel trackerStrip;
        Label trackerSummary;
        Button trackerButton;
        bool showTrackerSummary;

        void SetTimeView(int mode)
        {
            leftTime.Mode = usedTime.Mode = mode;
            units.Text = timeViews[mode];
            units.AccessibleName = "Time display format · " + units.Text;
            UpdateTimers();
        }

        WorkspaceMenu TimeViewMenu()
        {
            var menu = new WorkspaceMenu(true, layoutScale, units.Width);
            for (int i = 0; i < timeViews.Length; i++)
            {
                int mode = i;
                menu.AddAction(timeViews[i], (o, e) => SetTimeView(mode), mode == leftTime.Mode);
            }
            return menu;
        }

        void BuildTimers()
        {
            var page = Page("Timers");
            var left = timerLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = Padding.Empty };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 305));
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            left.SizeChanged += (o, e) => FitTimerTable();
            timerHero = new TimerOverviewCard();
            timerHero.Padding = new Padding(24, 16, 24, 16);
            timerHero.Dock = DockStyle.Fill;
            timerHero.Margin = Padding.Empty;
            var inner = timerSummary = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Margin = Padding.Empty, BackColor = UI.HeroSurface };
            UI.SetSurface(inner, SurfaceRole.Hero);
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (int height in new[] { 50, 120, 47 })
                inner.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var titleRow = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            selectedTitle = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, UseMnemonic = false, ForeColor = UI.HeroBrightText, Font = new Font("Segoe UI", 17, FontStyle.Bold) };
            UI.SetTone(selectedTitle, LabelTone.HeroTitle);
            units = new SoftButton
            {
                Text = timeViews[0],
                Dock = DockStyle.Right,
                Width = 138,
                AutoSize = false,
                MinimumSize = Size.Empty,
                DropArrow = true,
                DarkSurface = true,
                AccessibleName = "Time display format · " + timeViews[0]
            };
            units.Click += (o, e) => ShowWorkspaceMenu(TimeViewMenu(), units, true);
            titleRow.Controls.Add(selectedTitle);
            titleRow.Controls.Add(units);
            inner.Controls.Add(titleRow, 0, 0);
            var comparison = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = new Padding(0, 10, 0, 0) };
            timerComparison = comparison;
            comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
            comparison.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
            leftTime = new IntervalColumn("Time remaining", true);
            usedTime = new IntervalColumn("Elapsed since start", false);
            comparison.CellPaint += (o, e) =>
            {
                if (e.Column != 1)
                    return;
                using (var rule = new Pen(UI.HeroDivider))
                    e.Graphics.DrawLine(rule, e.CellBounds.Left + 1, e.CellBounds.Top + 5, e.CellBounds.Left + 1, e.CellBounds.Bottom - 7);
            };
            comparison.Controls.Add(leftTime, 0, 0);
            comparison.Controls.Add(usedTime, 1, 0);
            inner.Controls.Add(comparison, 0, 1);
            var trackRow = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(0, 4, 0, 6) };
            timerProgressRow = trackRow;
            progressTrack = new CountdownTrack { Dock = DockStyle.Bottom, Height = 34, Font = new Font("Segoe UI", 9), AccessibleName = "Countdown milestones" };
            progressLabel = new Label { Dock = DockStyle.Top, Height = 23, ForeColor = UI.HeroBrightText, AutoEllipsis = true };
            UI.SetTone(progressLabel, LabelTone.HeroTitle);
            trackRow.Controls.Add(progressTrack);
            trackRow.Controls.Add(progressLabel);
            inner.Controls.Add(trackRow, 0, 2);
            detail = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty, ForeColor = UI.HeroBrightText };
            UI.SetTone(detail, LabelTone.HeroTitle);
            inner.Controls.Add(detail, 0, 3);
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
            BuildActivityStrip(inner);
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
            BuildTrackerStrip(inner);
            timerHero.Controls.Add(inner);
            left.Controls.Add(timerHero, 0, 0);

            toggle = UI.Primary("Start timer", (s, e) => { var t = Selected(); if (t != null) PopupAction(t.Id, false); });
            var editButton = UI.Button("Edit timer", (s, e) => EditTimer(Selected()));
            var extendButton = UI.Button("+5 min", (s, e) => { var t = Selected(); if (t != null) PopupAction(t.Id, true); });
            var popupsButton = UI.Button("Popups…", (s, e) => ChoosePopups());

            actionHost = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            var actions = new TableLayoutPanel { ColumnCount = 4, RowCount = 1, Margin = Padding.Empty, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            var actionButtons = new[] { toggle, editButton, extendButton, popupsButton };
            float[] weights = { 30f, 25f, 20f, 25f };
            for (int i = 0; i < actionButtons.Length; i++)
            {
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, weights[i]));
                var button = actionButtons[i];
                button.AutoSize = false;
                button.Dock = DockStyle.Fill;
                button.MinimumSize = Size.Empty;
                button.Margin = new Padding(0, 0, i == actionButtons.Length - 1 ? 0 : 10, 0);
                actions.Controls.Add(button, i, 0);
            }
            timerActions = actions;
            actionHost.Controls.Add(actions);
            actionHost.ClientSizeChanged += (o, e) => FitTimerActions();
            left.Controls.Add(actionHost, 0, 1);

            var saved = timerListCard = UI.Card();
            saved.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            var savedTitle = timerListHeading = new Panel { Dock = DockStyle.Top, Height = 51, Padding = new Padding(5, 2, 0, 9), BackColor = UI.CardBg };
            UI.SetSurface(savedTitle, SurfaceRole.Card);
            var label = UI.Label("Your timers", 13);
            label.Dock = DockStyle.Left;
            savedTitle.Controls.Add(label);
            timerGrid = UI.Grid("Timer", "Status", "Remaining", "Finish / start");
            timerGrid.SelectionChanged += (s, e) => UpdateTimers();
            timerGrid.Columns[0].FillWeight = 100;
            timerGrid.Columns[1].FillWeight = 65;
            timerGrid.Columns[2].FillWeight = 135;
            timerGrid.Columns[3].FillWeight = 125;
            timerGrid.Columns[1].MinimumWidth = 85;
            timerGrid.CellFormatting += (s, e) =>
            {
                if (e.ColumnIndex == 1 && e.Value != null)
                {
                    e.CellStyle.ForeColor = (string)e.Value == "Running" ? UI.StatusRunningFg : UI.Muted;
                    e.CellStyle.SelectionForeColor = UI.SelectionFg;
                }
            };
            saved.Controls.Add(timerGrid);
            saved.Controls.Add(savedTitle);
            left.Controls.Add(saved, 0, 2);
            timerGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            timerGrid.Columns.Add(new DataGridViewButtonColumn
            {
                Name = "Edit",
                Text = "Edit",
                UseColumnTextForButtonValue = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = 76,
                MinimumWidth = 54,
                FlatStyle = FlatStyle.Flat
            });
            UI.StyleGrid(timerGrid);
            timerGrid.CellContentClick += (o, e) => { if (e.ColumnIndex == 4 && e.RowIndex >= 0) EditTimerAtRow(e.RowIndex); };
            timerGrid.CellDoubleClick += (o, e) => { if (e.RowIndex >= 0 && e.ColumnIndex != 4) EditTimerAtRow(e.RowIndex); };
            timerGrid.RowsAdded += (o, e) => FitTimerTable();
            timerGrid.RowsRemoved += (o, e) => FitTimerTable();

            editor = new Form
            {
                Text = "New timer",
                Font = Font,
                BackColor = UI.CardBg,
                ForeColor = UI.Green,
                ClientSize = new Size(410, 560),
                Padding = new Padding(24),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                AutoScaleDimensions = new SizeF(96, 96),
                AutoScaleMode = AutoScaleMode.Dpi,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
            UI.SetSurface(editor, SurfaceRole.Card);
            editor.HandleCreated += (o, e) => UI.MatchTitleBar(editor);
            var form = UI.Stack();
            form.BackColor = UI.CardBg;
            UI.SetSurface(form, SurfaceRole.Card);
            form.Padding = new Padding(0);
            form.Controls.Add(UI.Label("Duration presets", 10));
            var presets = new FlowLayoutPanel { Width = 310, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 6) };
            presets.Controls.AddRange(new[] {
    UI.Button("5 min", (s, e) => Preset(0, 0, 5)),
    UI.Button("15 min", (s, e) => Preset(0, 0, 15)),
    UI.Button("25 min", (s, e) => Preset(0, 0, 25)),
    UI.Button("1 hour", (s, e) => Preset(0, 1, 0)),
    UI.Button("1 day", (s, e) => Preset(1, 0, 0)),
    UI.Button("1 year", (s, e) => Preset(365, 0, 0))
   });
            foreach (Button b in presets.Controls)
            {
                b.AutoSize = false;
                b.MinimumSize = new Size(72, 34);
                b.Size = new Size(88, 34);
            }
            form.Controls.Add(presets);
            timerName = new TextBox { Text = "My timer", MaxLength = 80, Font = new Font("Segoe UI", 11), BorderStyle = BorderStyle.FixedSingle };
            form.Controls.Add(UI.Field("Timer name", timerName, 286));
            durationRadio = new RadioButton { Text = "Duration", Checked = true, AutoSize = true, Margin = new Padding(0, 5, 16, 5) };
            dateRadio = new RadioButton { Text = "Until a date", AutoSize = true, Margin = new Padding(0, 5, 0, 5) };
            form.Controls.Add(UI.Row(durationRadio, dateRadio));
            days = UI.Number(1000000, 0, 136);
            hours = UI.Number(23, 0, 110);
            minutes = UI.Number(59, 25, 136);
            seconds = UI.Number(59, 0, 110);
            var df = new FlowLayoutPanel { Width = 286, Height = 156, WrapContents = true, Margin = new Padding(0), BackColor = UI.CardBg };
            UI.SetSurface(df, SurfaceRole.Card);
            df.Controls.AddRange(new[] { UI.Field("Days", days, 136), UI.Field("Hours", hours, 110), UI.Field("Minutes", minutes, 136), UI.Field("Seconds", seconds, 110) });
            durationFields = df;
            form.Controls.Add(df);
            target = new DateTimePicker { Format = DateTimePickerFormat.Short };
            finishTime = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true };
            var dates = new FlowLayoutPanel { Width = 286, Height = 144, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0) };
            dates.Controls.Add(UI.Row(UI.Field("Finish date", target, 144), UI.Field("Local time", finishTime, 108)));
            dateFields = dates;
            dates.Visible = false;
            form.Controls.Add(dates);
            draftActivityButton = UI.Button("Activities…", (s, e) => ConfigureDraftActivities());
            draftBreakButton = UI.Button("Breaks…", (s, e) => ConfigureDraftBreaks());
            form.Controls.Add(UI.Row(draftActivityButton, draftBreakButton));
            var start = UI.Primary("Start this timer", (s, e) => CreateTimer(true));
            start.Width = 286;
            start.AutoSize = false;
            start.Height = 42;
            form.Controls.Add(start);
            form.Controls.Add(UI.Row(UI.Button("Save for later", (s, e) => CreateTimer(false)),
             UI.Button("Repeating timer…", (s, e) => CreateRepeatingTimer())));
            durationRadio.CheckedChanged += (s, e) =>
            {
                durationFields.Visible = durationRadio.Checked;
                dateFields.Visible = !durationRadio.Checked;
                UI.FitDialogToStack(editor, form);
            };
            editor.VisibleChanged += (s, e) => UI.FitDialogToStack(editor, form);
            editor.Controls.Add(form);
            UI.ApplyControlTree(editor);
            page.Controls.Add(left);
        }

        void BuildActivityStrip(TableLayoutPanel summary)
        {
            activityStrip = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            firstActivity = new Label { Dock = DockStyle.Top, ForeColor = UI.HeroBrightText, AutoEllipsis = true, UseMnemonic = false };
            UI.SetTone(firstActivity, LabelTone.HeroTitle);
            secondActivity = new Label { Dock = DockStyle.Top, ForeColor = UI.HeroCaption, AutoEllipsis = true, UseMnemonic = false };
            UI.SetTone(secondActivity, LabelTone.HeroCaption);
            var text = new Panel { Dock = DockStyle.Fill };
            text.Controls.Add(secondActivity);
            text.Controls.Add(firstActivity);
            activityStrip.Controls.Add(text);
            summary.Controls.Add(activityStrip, 0, 4);
        }

        void UpdateActivityStrip(Countdown timer, DateTime now)
        {
            var entries = timer == null ? new List<TimerActivity>() : timer.Activities.Where(entry => entry.FinishUtc > now)
             .OrderBy(entry => entry.StartUtc <= now ? entry.FinishUtc : entry.StartUtc).Take(2).ToList();
            int lines = timer == null || timer.Activities.Count == 0 ? 0 : Math.Max(1, entries.Count);
            firstActivity.Text = entries.Count == 0 ? "Activities finished" : ActivityCountdown(entries[0], now);
            secondActivity.Text = entries.Count < 2 ? "" : ActivityCountdown(entries[1], now);
            activityStrip.Visible = lines > 0;
            if (activityLines != lines)
            {
                activityLines = lines;
                ReflowTimerPage();
            }
        }

        static string ActivityCountdown(TimerActivity activity, DateTime now)
        {
            bool active = activity.StartUtc <= now;
            var left = (active ? activity.FinishUtc : activity.StartUtc) - now;
            string clock = left.Days > 0 ? Countdown.Format(left) : left.ToString(@"hh\:mm\:ss");
            return activity.Name + "  ·  " + (active ? "Ends in " : "Starts in ") + clock;
        }

        void BuildTrackerStrip(TableLayoutPanel summary)
        {
            trackerStrip = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            trackerSummary = new Label { Dock = DockStyle.Fill, ForeColor = UI.HeroBrightText, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            UI.SetTone(trackerSummary, LabelTone.HeroTitle);
            trackerButton = new SoftButton { Text = "Open tracker", Dock = DockStyle.Right, AutoSize = false, DarkSurface = true, Width = 160 };
            trackerButton.Click += (o, e) => OpenTrackers(Selected() == null ? null : Selected().TrackerId);
            trackerStrip.Controls.Add(trackerSummary);
            trackerStrip.Controls.Add(trackerButton);
            summary.Controls.Add(trackerStrip, 0, 5);
        }

        void UpdateTrackerStrip(Countdown timer)
        {
            var tracker = timer == null || String.IsNullOrEmpty(timer.TrackerId) ? null : state.Trackers.Find(item => item.Id == timer.TrackerId);
            bool show = tracker != null;
            if (show)
                trackerSummary.Text = tracker.Name + "  ·  " + tracker.Records.Count + " records  ·  " + tracker.OpenCount() + " open";
            trackerStrip.Visible = show;
            if (showTrackerSummary != show)
            {
                showTrackerSummary = show;
                ReflowTimerPage();
            }
        }

        void OpenTrackers(string preferredId = null)
        {
            using (var tracker = new TrackerWindow(state.Trackers, preferredId, () =>
            {
                var available = new HashSet<string>(state.Trackers.Select(item => item.Id));
                foreach (var timer in state.Timers)
                    if (timer.TrackerId != null && !available.Contains(timer.TrackerId))
                        timer.TrackerId = null;
                Save();
                UpdateTrackerStrip(Selected());
            }))
                tracker.ShowDialog(this);
        }

        static TrackerDefinition SampleTracker()
        {
            var tracker = TrackerDefinition.Create();
            tracker.Name = "Reading List";
            tracker.TitleLabel = "Book";
            tracker.DateLabel = "Added on";
            var author = new TrackerField { Name = "Author" };
            tracker.Fields.Add(author);

            var samples = new[]
            {
                new { Title = "Designing Data-Intensive Applications", Author = "Martin Kleppmann", DaysAgo = 2, Status = 2 },
                new { Title = "Windows Internals, Part 1", Author = "Pavel Yosifovich", DaysAgo = 4, Status = 1 },
                new { Title = "CLR via C#", Author = "Jeffrey Richter", DaysAgo = 8, Status = 2 },
                new { Title = "Systems Performance", Author = "Brendan Gregg", DaysAgo = 11, Status = 1 },
                new { Title = "Database Internals", Author = "Alex Petrov", DaysAgo = 15, Status = 0 },
                new { Title = "Concurrency in C# Cookbook", Author = "Stephen Cleary", DaysAgo = 18, Status = 2 },
                new { Title = "Computer Systems: A Programmer's Perspective", Author = "Randal E. Bryant", DaysAgo = 22, Status = 1 },
                new { Title = "C# in Depth", Author = "Jon Skeet", DaysAgo = 27, Status = 2 },
                new { Title = "Operating Systems: Three Easy Pieces", Author = "Remzi Arpaci-Dusseau", DaysAgo = 32, Status = 1 },
                new { Title = "Effective C#", Author = "Bill Wagner", DaysAgo = 38, Status = 2 },
                new { Title = "Game Programming Patterns", Author = "Robert Nystrom", DaysAgo = 44, Status = 0 },
                new { Title = "The Pragmatic Programmer", Author = "David Thomas", DaysAgo = 49, Status = 2 }
            };

            foreach (var item in samples)
            {
                var record = new TrackerRecord
                {
                    Title = item.Title,
                    Date = DateTime.Today.AddDays(-item.DaysAgo),
                    StatusId = tracker.Statuses[item.Status].Id
                };
                record.Values.Add(new TrackerValue { FieldId = author.Id, Value = item.Author });
                tracker.Records.Add(record);
            }

            return tracker;
        }

        void ConfigureDraftActivities()
        {
            using (var dialog = new TimerActivityOptions(draftActivities))
            {
                if (dialog.ShowDialog(editor) != DialogResult.OK)
                    return;
                draftActivities = dialog.Items.ToList();
                draftActivityButton.Text = draftActivities.Count == 0 ? "Activities…" : "Activities (" + draftActivities.Count + ")…";
            }
        }

        void ConfigureDraftBreaks()
        {
            using (var dialog = new BreakReminderOptions(draftBreaks))
            {
                if (dialog.ShowDialog(editor) != DialogResult.OK)
                    return;
                draftBreaks = dialog.Offsets.ToList();
                draftBreakButton.Text = draftBreaks.Count == 0 ? "Breaks…" : "Breaks (" + draftBreaks.Count + ")…";
            }
        }

        void PrepareNewTimer()
        {
            timerName.Text = "My timer";
            Preset(0, 0, 25);
            draftActivities.Clear();
            draftBreaks.Clear();
            draftActivityButton.Text = "Activities…";
            draftBreakButton.Text = "Breaks…";
            var localFinish = DateTime.UtcNow.AddMinutes(5).ToLocalTime();
            target.Value = localFinish;
            finishTime.Value = localFinish;
            dateFields.Visible = false;
            durationFields.Visible = true;
            editor.PerformAutoScale();
        }

        void OpenNewTimer()
        {
            PrepareNewTimer();
            editor.ShowDialog(this);
        }
        void Preset(int d, int h, int m)
        {
            durationRadio.Checked = true;
            days.Value = d;
            hours.Value = h;
            minutes.Value = m;
            seconds.Value = 0;
        }
        TimeSpan ReadDuration()
        {
            return new TimeSpan((int)days.Value, (int)hours.Value, (int)minutes.Value, (int)seconds.Value);
        }

        TimeSpan SafeDraftDuration()
        {
            if (dateRadio.Checked)
                return TimeSpan.FromMinutes(25);
            var duration = ReadDuration();
            return duration >= TimeSpan.FromSeconds(1) && duration <= Countdown.Maximum ? duration : TimeSpan.FromMinutes(25);
        }

        DateTime ChosenDeadline()
        {
            var date = target.Value.Date.AddHours(finishTime.Value.Hour).AddMinutes(finishTime.Value.Minute).AddSeconds(finishTime.Value.Second);
            var local = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
            if (TimeZoneInfo.Local.IsInvalidTime(local))
                throw new ArgumentException("Choose a time outside the daylight-saving gap.");
            return TimeZoneInfo.ConvertTimeToUtc(local);
        }

        string EnteredTimerName()
        {
            return String.IsNullOrWhiteSpace(timerName.Text) ? "Timer" : timerName.Text.Trim();
        }

        void CreateTimer(bool run)
        {
            Guard(() =>
            {
                DateTime now = DateTime.UtcNow;
                if (dateRadio.Checked)
                {
                    var deadline = ChosenDeadline();
                    var timer = Countdown.Create(EnteredTimerName(), deadline - now, now);
                    timer.SetDeadline(deadline, now);
                    timer.SetActivities(draftActivities, now);
                    if (draftBreaks.Count > 0)
                        timer.SetBreaks(draftBreaks, now);
                    if (!run)
                        timer.Pause(now);
                    SaveNewTimer(timer);
                }
                else
                    AddTimer(EnteredTimerName(), ReadDuration(), run, draftActivities, draftBreaks);
                if (editor.Visible)
                    editor.DialogResult = DialogResult.OK;
            });
        }

        void CreateRepeatingTimer()
        {
            Guard(() =>
            {
                using (var schedule = new TimerRepeatOptions(null, SafeDraftDuration(), false))
                {
                    if (schedule.ShowDialog(editor) != DialogResult.OK)
                        return;
                    AddRepeatingTimer(EnteredTimerName(), schedule.Result, DateTime.UtcNow, draftActivities, draftBreaks);
                    editor.DialogResult = DialogResult.OK;
                }
            });
        }

        void AddRepeatingTimer(string name, TimerRepeat rule, DateTime now, IEnumerable<TimerActivity> entries = null, IEnumerable<int> breaks = null)
        {
            var timer = Countdown.Create(name, TimeSpan.FromTicks(rule.PlannedDurationTicks), now);
            timer.SetRepeat(rule, now);
            if (entries != null)
                timer.SetActivities(entries, now);
            if (breaks != null)
                timer.SetBreaks(breaks, now);
            SaveNewTimer(timer);
        }

        void AddTimer(string name, TimeSpan duration, bool run, IEnumerable<TimerActivity> entries = null, IEnumerable<int> breaks = null)
        {
            var now = DateTime.UtcNow;
            var timer = Countdown.Create(name, duration, now);
            if (breaks != null)
                timer.SetBreaks(breaks, now);
            if (run)
                timer.Start(now);
            if (entries != null)
                timer.SetActivities(entries, now);
            SaveNewTimer(timer);
        }

        void SaveNewTimer(Countdown timer)
        {
            if (state.Timers.Count >= 1000)
                throw new ArgumentException("Please remove an old timer before creating more.");
            state.Timers.Add(timer);
            RefreshTimers();
            foreach (DataGridViewRow row in timerGrid.Rows)
                if ((string)row.Tag == timer.Id)
                {
                    row.Selected = true;
                    timerGrid.CurrentCell = row.Cells[0];
                }
            Save();
            UpdateTimers();
        }

        void RefreshTimers()
        {
            string id = Selected() == null ? null : Selected().Id;
            timerGrid.Rows.Clear();
            foreach (var t in state.Timers)
            {
                int i = timerGrid.Rows.Add(t.Name, "", "", "");
                timerGrid.Rows[i].Tag = t.Id;
                if (t.Id == id)
                    timerGrid.Rows[i].Selected = true;
            }
            if (timerGrid.Rows.Count > 0)
            {
                var row = timerGrid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => (string)r.Tag == id) ?? timerGrid.Rows[0];
                timerGrid.CurrentCell = row.Cells[0];
                row.Selected = true;
            }
            UpdateTimers();
        }

        void UpdateTimers()
        {
            if (timerGrid == null)
                return;
            DateTime now = DateTime.UtcNow;
            var zone = TimeZoneInfo.Local;
            foreach (DataGridViewRow row in timerGrid.Rows)
            {
                var timer = state.Timers.Find(x => x.Id == (string)row.Tag);
                if (timer == null)
                    continue;
                row.Cells[1].Value = timer.Status;
                row.Cells[2].Value = Countdown.Format(timer.Remaining(now));
                DateTime next = timer.NextScheduledStart(zone);
                bool showFinish = timer.HasFixedFinish && (!timer.Finished || next == DateTime.MinValue);
                var localDate = showFinish ? timer.DueUtc.ToLocalTime() : next.ToLocalTime();
                var schedule = row.Cells[3];
                bool dateKnown = showFinish || next != DateTime.MinValue;
                bool compact = schedule.OwningColumn.Width < Space(154);
                schedule.Value = dateKnown ? (showFinish ? "" : "Starts ") + localDate.ToString(compact ? "d MMM HH:mm" : "yyyy-MM-dd HH:mm:ss") : "—";
                schedule.ToolTipText = dateKnown ? localDate.ToString("F") : "";
            }
            var selected = Selected();
            bool has = selected != null;
            TimeSpan remaining = has ? selected.Remaining(now) : TimeSpan.Zero;
            if (has)
                selected.RecoverStart(now);
            selectedTitle.Text = has ? selected.Name : "No timer selected";
            leftTime.Display(now, now.Add(remaining));
            var end = has ? selected.ElapsedEnd(now) : now;
            usedTime.Display(has && selected.StartedUtc != DateTime.MinValue ? selected.StartedUtc : end, end);
            usedTime.Caption = has && selected.EstimatedStart ? "Elapsed (estimated start)" : "Elapsed since start";
            detail.Text = has ? DescribeTimer(selected, now, zone) : "Choose New timer to set a duration or finish date.";
            detail.AutoEllipsis = true;
            UpdateActivityStrip(selected, now);
            UpdateTrackerStrip(selected);
            toggle.Text = has ? selected.ActionLabel : "Start timer";
            progressLabel.Text = has ? progressTrack.UpdateProgress(selected.DurationTicks, remaining) : "";
            timerActions.Enabled = units.Enabled = has;
            leftTime.Visible = usedTime.Visible = progressLabel.Visible = progressTrack.Visible = has;
        }

        static string DescribeTimer(Countdown timer, DateTime now, TimeZoneInfo zone)
        {
            DateTime next = timer.NextScheduledStart(zone);
            if (next != DateTime.MinValue && (timer.Finished || !timer.HasStarted))
                return "Next start  ·  " + next.ToLocalTime().ToString("g") + "  ·  " + timer.Repeat.Description;
            if (timer.HasFixedFinish)
            {
                string stamp = timer.DueUtc.ToLocalTime().ToString("g");
                if (timer.Finished)
                    return "Finished  ·  " + stamp;
                if (!timer.Running)
                    return (timer.DueUtc <= now ? "Finish time passed" : "Alerts paused") + "  ·  " + stamp;
                return "Finishes  ·  " + stamp + (timer.Repeat == null ? "" : "  ·  Repeats " + timer.Repeat.Description.ToLowerInvariant());
            }
            return timer.HasStarted ? "Countdown paused" : "Ready to start";
        }
    }
}
