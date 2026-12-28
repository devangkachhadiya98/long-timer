using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LongTimer
{
    public partial class MainForm
    {
        public void RenderScreens(string folder, int width)
        {
            Directory.CreateDirectory(folder);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-20000, -20000);
            ShowInTaskbar = false;
            ClientSize = new Size(width, 850);
            Show();
            CreateControl();
            for (int i = 0; i < tabs.TabCount; i++)
            {
                tabs.SelectedIndex = i;
                UpdateNavigation();
                PerformLayout();
                tabs.PerformLayout();
                using (var bitmap = new Bitmap(Width, Height))
                {
                    DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                    bitmap.Save(Path.Combine(folder, new[] { "Timers", "Stopwatch", "Reminders", "Clock", "Activity", "Settings" }[i] + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            PrepareNewTimer();
            RenderWindow(editor, Path.Combine(folder, "New timer.png"));
            tabs.SelectedIndex = 0;
            SetTimeView(1);
            using (var bitmap = new Bitmap(Width, Height))
            {
                DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                bitmap.Save(Path.Combine(folder, "Timer calendar.png"));
            }
            using (var menu = TimeViewMenu())
                RenderMenu(menu, Path.Combine(folder, "Time display menu.png"));
            using (var edit = new TimerOptions(Selected(), state.AlertSound, PreviewNotificationSound, state.Trackers))
            {
                var editorTabs = edit.Controls.OfType<TabControl>().Single();
                foreach (TabPage section in editorTabs.TabPages)
                {
                    editorTabs.SelectedTab = section;
                    RenderWindow(edit, Path.Combine(folder, "Edit " + section.Text + ".png"));
                }
            }
            var demoTracker = SampleTracker();
            state.Trackers.Add(demoTracker);
            using (var tracker = new TrackerWindow(state.Trackers, demoTracker.Id, () => { }))
                RenderWindow(tracker, Path.Combine(folder, "Trackers.png"));
            using (var designer = new TrackerDesignDialog(demoTracker))
                RenderWindow(designer, Path.Combine(folder, "Edit tracker.png"));
            SetTimeView(0);
            using (var picker = new PopupPicker(state.Timers, state.Timers.Take(2).Select(t => t.Id), false))
                RenderWindow(picker, Path.Combine(folder, "Popup picker.png"));
            foreach (PopupLayout layout in Enum.GetValues(typeof(PopupLayout)))
            {
                using (var widget = new TimerPopup(state.Timers.Take(1).ToList(), id => { }, id => { }, () => { }, layout, 78))
                using (var image = widget.CreateOverlayImage())
                    image.Save(Path.Combine(folder, layout + ".png"));
                using (var widget = new TimerPopup(() => new StopwatchReading("02:31:09.5", true, 3), () => { }, () => { }, () => { }, layout))
                using (var image = widget.CreateOverlayImage())
                    image.Save(Path.Combine(folder, "Stopwatch " + layout + ".png"));
            }

            // Capture clean Dark + Teal demo renders before ValidateInteractions mutates demo state
            Action<int, string> capturePage = (tabIndex, fileName) =>
            {
                tabs.SelectedIndex = tabIndex;
                UpdateNavigation();
                PerformLayout();
                tabs.PerformLayout();
                using (var bitmap = new Bitmap(Width, Height))
                {
                    DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                    bitmap.Save(Path.Combine(folder, fileName), System.Drawing.Imaging.ImageFormat.Png);
                }
            };

            state.ThemeMode = AppThemeMode.Dark;
            state.AccentArgb = UI.Accents[0].Primary.ToArgb(); // Teal
            ApplyAppearance();
            capturePage(0, "Dark-Timers.png");
            capturePage(1, "Dark-Stopwatch.png");
            capturePage(2, "Dark-Reminders.png");
            capturePage(3, "Dark-Clock.png");
            capturePage(5, "Dark-Settings.png");
            using (var darkEdit = new TimerOptions(Selected(), state.AlertSound, PreviewNotificationSound, state.Trackers))
                RenderWindow(darkEdit, Path.Combine(folder, "Dark-Edit-Timer.png"));
            using (var darkPicker = new PopupPicker(state.Timers, state.Timers.Take(2).Select(t => t.Id), false))
                RenderWindow(darkPicker, Path.Combine(folder, "Dark-Popup-Picker.png"));
            foreach (PopupLayout layout in Enum.GetValues(typeof(PopupLayout)))
            {
                using (var widget = new TimerPopup(state.Timers.Take(1).ToList(), id => { }, id => { }, () => { }, layout, 86))
                using (var image = widget.CreateOverlayImage())
                    image.Save(Path.Combine(folder, "Dark-" + layout + ".png"));
            }

            // Capture clean Dark + Violet demo renders
            state.ThemeMode = AppThemeMode.Dark;
            state.AccentArgb = UI.Accents[2].Primary.ToArgb(); // Violet
            ApplyAppearance();
            capturePage(0, "DarkViolet-Timers.png");
            capturePage(5, "DarkViolet-Settings.png");
            using (var violetTracker = new TrackerWindow(state.Trackers, demoTracker.Id, () => { }))
                RenderWindow(violetTracker, Path.Combine(folder, "DarkViolet-Trackers.png"));

            // Restore Light + Teal baseline for regression suite
            state.ThemeMode = AppThemeMode.Light;
            state.AccentArgb = 0;
            ApplyAppearance();
            tabs.SelectedIndex = 0;
            UpdateNavigation();

            ValidateInteractions(folder);
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
            }
            SystemEvents.SessionEnding -= SessionEnding;
            Hide();
        }

        static void RenderMenu(WorkspaceMenu menu, string path)
        {
            menu.CreateControl();
            menu.PerformLayout();
            using (var bitmap = new Bitmap(menu.Width, menu.Height))
            {
                menu.DrawToBitmap(bitmap, new Rectangle(Point.Empty, menu.Size));
                bitmap.Save(path);
            }
        }

        void ValidateInteractions(string folder)
        {
            var results = new List<string>();
            Action<bool, string> check = (ok, name) =>
            {
                if (!ok)
                    throw new InvalidOperationException("UI regression: " + name);
                results.Add("PASS " + name);
            };
            tabs.SelectedIndex = 0;
            UpdateTimers();
            check(Selected() != null, "a saved timer is selected after load");
            check(Selected().FreezeWhenPaused, "duration timers default to freezing remaining time when paused");
            check(timerActions.Controls.Count == 4, "dashboard exposes Start/Pause, Edit timer, +5 min, and Popups actions");

            for (int mode = 0; mode < timeViews.Length; mode++)
            {
                using (var menu = TimeViewMenu())
                    menu.Items[mode].PerformClick();
                check(leftTime.Mode == mode && usedTime.Mode == mode && units.Text == timeViews[mode], "both columns change units from the menu");
                using (var menu = TimeViewMenu())
                    check(((ToolStripMenuItem)menu.Items[mode]).Checked, "time view shows its current selection");
            }
            SetTimeView(0);
            check(progressLabel.Text.StartsWith("Next milestone") && progressTrack.AccessibleDescription == progressLabel.Text,
             "next milestone is visible and announced");
            check(timeViews.All(view => TextRenderer.MeasureText(view, units.Font, Size.Empty, TextFormatFlags.NoPadding).Width < units.Width - units.Font.Height * 2),
             "all display modes fit the dropdown button");

            PrepareNewTimer();
            check(durationRadio.Checked && editor.Text == "New timer", "creation opens in duration mode");
            dateRadio.Checked = true;
            var defaultFinish = ChosenDeadline() - DateTime.UtcNow;
            check(defaultFinish.TotalMinutes > 4 && defaultFinish.TotalMinutes <= 5, "new timer calendar resets to a near-term local date and time");
            using (var entry = new TimerActivityEditor(null))
            {
                RenderWindow(entry, Path.Combine(folder, "Activity editor.png"));
                entry.Show();
                Descendants(entry).OfType<TextBox>().Single().Text = "Appointment";
                FindButton(entry, "Save activity").PerformClick();
                check(entry.Result != null && entry.Result.Name == "Appointment" && entry.Result.FinishUtc > entry.Result.StartUtc,
                 "activity editor saves a name and a local start and finish");
            }
            using (var breaks = new BreakReminderOptions(new[] { 30 }))
            {
                RenderWindow(breaks, Path.Combine(folder, "Break reminders.png"));
                breaks.Show();
                FindButton(breaks, "Add break").PerformClick();
                FindButton(breaks, "Save breaks").PerformClick();
                check(breaks.Offsets.SequenceEqual(new[] { 25, 30 }), "break editor adds and sorts offsets");
            }

            int before = state.Timers.Count;
            BeginInvoke((Action)(() =>
            {
                timerName.Text = "Sprint Timer";
                draftActivities.Add(new TimerActivity { Name = "Lunch", StartUtc = DateTime.UtcNow.AddMinutes(5), FinishUtc = DateTime.UtcNow.AddMinutes(15) });
                draftBreaks = new List<int> { 10 };
                FindButton(editor, "Start this timer").PerformClick();
            }));
            OpenNewTimer();
            check(state.Timers.Count == before + 1 && Selected().Running, "New timer dialog creates and closes");
            check(Selected().Activities.Single().Name == "Lunch" && firstActivity.Text.Contains("Starts in"), "new timer stores its activities and shows a mini countdown");
            check(Selected().Breaks.Single().AfterMinutes == 10, "new timer stores configured break reminders");
            using (var bitmap = new Bitmap(Width, Height))
            {
                DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                bitmap.Save(Path.Combine(folder, "Timer activities.png"));
            }

            // Test Edit Timer -> Set new duration + cross-tab Repeat/Alerts/Status interconnections
            bool disabledAlertsForShortTimer = false, repeatHidWhenOff = false, repeatSyncedDuration = false, statusDependentsToggled = false, inlineBreakAdded = false, activityFlaggedOutside = false;
            BeginInvoke((Action)(() =>
            {
                var options = Application.OpenForms.OfType<TimerOptions>().Single();
                var editTabs = options.Controls.OfType<TabControl>().Single();
                Descendants(options).OfType<RadioButton>().Single(r => r.Text == "Set new duration").Checked = true;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Days").Value = 0;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Hours").Value = 2;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Minutes").Value = 0;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Seconds").Value = 0;

                editTabs.SelectedIndex = 2; // Alerts
                var weekBox = Descendants(options).OfType<CheckBox>().Single(c => c.Text == "One week before the finish");
                var dayBox = Descendants(options).OfType<CheckBox>().Single(c => c.Text == "One day before the finish");
                disabledAlertsForShortTimer = !weekBox.Enabled && !dayBox.Enabled;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Break hours").Value = 0;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Break minutes").Value = 15;
                FindButton(editTabs.TabPages[2], "Add break").PerformClick();
                inlineBreakAdded = true;

                editTabs.SelectedIndex = 1; // Repeat
                var repeatCombo = Descendants(editTabs.TabPages[1]).OfType<ComboBox>().Single();
                var startPicker = Descendants(editTabs.TabPages[1]).OfType<DateTimePicker>().Single(d => d.AccessibleName == "Start time (local)");
                repeatHidWhenOff = repeatCombo.SelectedIndex == 4 && !startPicker.Visible;
                repeatCombo.SelectedIndex = 0; // Every day
                repeatSyncedDuration = startPicker.Visible && Descendants(editTabs.TabPages[1]).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Repeat hours").Value == 2;
                repeatCombo.SelectedIndex = 4; // Restore Does not repeat

                editTabs.SelectedIndex = 3; // Status updates
                var pausedOpt = Descendants(editTabs.TabPages[3]).OfType<CheckBox>().Single(c => c.Text == "Send status updates while paused");
                var wakeOpt = Descendants(editTabs.TabPages[3]).OfType<CheckBox>().Single(c => c.Text == "When Windows wakes from sleep or hibernation");
                bool disabledWithoutTrigger = !pausedOpt.Enabled;
                wakeOpt.Checked = true;
                bool enabledWithTrigger = pausedOpt.Enabled;
                wakeOpt.Checked = false;
                statusDependentsToggled = disabledWithoutTrigger && enabledWithTrigger && !pausedOpt.Enabled;

                editTabs.SelectedIndex = 4; // Activities (Lunch starts at +5 min inside 2h timer; push deadline back to 1 min? Check status via existing Lunch vs post-window)
                var activityList = Descendants(editTabs.TabPages[4]).OfType<ListView>().Single();
                activityFlaggedOutside = activityList.Items.Count == 1 && activityList.Items[0].SubItems[3].Text == "Upcoming";

                FindButton(options, "Save changes").PerformClick();
            }));
            EditTimer(Selected());
            check(Selected().DurationTicks == TimeSpan.FromHours(2).Ticks && Selected().FreezeWhenPaused, "Edit timer applies new duration cleanly");
            check(disabledAlertsForShortTimer, "deadline notifications disable when timer is under one day");
            check(inlineBreakAdded && Selected().Breaks.Any(b => b.AfterMinutes == 15), "inline break editor adds break directly in Alerts tab");
            check(repeatHidWhenOff && repeatSyncedDuration, "Repeat tab hides fields when disabled and syncs Tab 1 duration");
            check(statusDependentsToggled, "Status updates dependent options enable only when a trigger exists");
            check(activityFlaggedOutside, "Activities tab tracks activity window status live");

            // Test Edit Timer -> Inline Add time (+)
            TimeSpan beforeAdd = Selected().Remaining(DateTime.UtcNow);
            BeginInvoke((Action)(() =>
            {
                var options = Application.OpenForms.OfType<TimerOptions>().Single();
                Descendants(options).OfType<RadioButton>().Single(r => r.Text == "Add time (+)").Checked = true;
                Descendants(options).OfType<NumericUpDown>().Single(n => n.AccessibleName == "Add minutes").Value = 15;
                FindButton(options, "Save changes").PerformClick();
            }));
            EditTimer(Selected());
            check((Selected().Remaining(DateTime.UtcNow) - beforeAdd).TotalMinutes > 14.5, "inline Add time (+) extends timer without nested modal dialog");

            // Test Edit Timer -> Set finish date & time and verify Outside window flagging
            Selected().SetActivities(new[] { new TimerActivity { Name = "Far Future Check", StartUtc = DateTime.UtcNow.AddDays(30), FinishUtc = DateTime.UtcNow.AddDays(30).AddHours(1) } }, DateTime.UtcNow);
            bool futureFlaggedOutside = false;
            BeginInvoke((Action)(() =>
            {
                var options = Application.OpenForms.OfType<TimerOptions>().Single();
                var editTabs = options.Controls.OfType<TabControl>().Single();
                Descendants(options).OfType<RadioButton>().Single(r => r.Text == "Set finish date & time").Checked = true;
                Descendants(options).OfType<DateTimePicker>().Single(c => c.AccessibleName == "Finish date").Value = DateTime.Today.AddDays(14);
                editTabs.SelectedIndex = 4;
                var list = Descendants(editTabs.TabPages[4]).OfType<ListView>().Single();
                futureFlaggedOutside = list.Items.Cast<ListViewItem>().Any(row => row.SubItems[3].Text == "Outside window");
                FindButton(options, "Save changes").PerformClick();
            }));
            EditTimer(Selected());
            check(Selected().DueUtc.ToLocalTime().Date == DateTime.Today.AddDays(14) && !Selected().FreezeWhenPaused, "Edit timer applies the new deadline and fixed-finish pause mode");
            check(futureFlaggedOutside, "Activities tab warns when an activity starts outside the timer window");

            BeginInvoke((Action)(() =>
            {
                var options = Application.OpenForms.OfType<TimerOptions>().Single();
                Descendants(options).OfType<RadioButton>().Single(r => r.Text == "Set new duration").Checked = true;
                Descendants(options).OfType<RadioButton>().Single(r => r.Text == "Keep current timing").Checked = true;
                FindButton(options, "Save changes").PerformClick();
            }));
            EditTimer(Selected());
            check(!Selected().FreezeWhenPaused, "switching back to Keep current timing restores original pause behavior");
            var durableDeadline = Selected().DueUtc;
            toggle.PerformClick();
            check(!Selected().Running && toggle.Text == "Resume alerts" && detail.Text.Contains("Alerts paused"), "fixed finish pause is clear on dashboard");
            toggle.PerformClick();
            check(Selected().Running && Selected().DueUtc == durableDeadline, "primary pause button does not shift finish");

            using (var schedule = new TimerRepeatOptions(null, TimeSpan.FromMinutes(25), false))
            {
                RenderWindow(schedule, Path.Combine(folder, "Repeat schedule.png"));
                schedule.Show();
                check(Descendants(schedule).OfType<FlowLayoutPanel>().First().ClientRectangle.Contains(FindButton(schedule, "Create repeating timer").Parent.Bounds),
                 "schedule buttons fit the dialog at the current DPI");
                var picker = Descendants(schedule).OfType<DateTimePicker>().Single(c => c.AccessibleName == "Start time (local)");
                picker.Value = DateTime.Today.AddHours(7).AddMinutes(15);
                FindButton(schedule, "Create repeating timer").PerformClick();
                check(schedule.Result != null && schedule.Result.StartMinute == 435 && schedule.Result.Days == TimerRepeat.AllDays, "daily start time is saved from the schedule dialog");
                check(schedule.Result.DurationTicks == TimeSpan.FromMinutes(25).Ticks, "schedule dialog retains the requested duration");
                AddRepeatingTimer("Scheduled example", schedule.Result, DateTime.UtcNow);
                check(Selected().Status == "Scheduled" && detail.Text.StartsWith("Next start"), "saved repeating timer shows its next start");
                state.Timers.Remove(Selected());
                RefreshTimers();
                var row = timerGrid.Rows.Cast<DataGridViewRow>().First(r => state.Timers.Any(t => t.Id == (string)r.Tag && t.DueUtc == durableDeadline));
                timerGrid.CurrentCell = row.Cells[0];
                row.Selected = true;
            }

            var overnightRepeat = new TimerRepeat { Days = TimerRepeat.WorkDays, StartMinute = 1320, FinishMinute = 360 };
            using (var schedule = new TimerRepeatOptions(overnightRepeat, TimeSpan.FromMinutes(25), true))
            {
                RenderWindow(schedule, Path.Combine(folder, "Repeat finish time.png"));
                schedule.Show();
                var finish = Descendants(schedule).OfType<DateTimePicker>().Single(c => c.AccessibleName == "Finish time (local)");
                check(finish.Enabled && finish.Value.Hour == 6 && Descendants(schedule).OfType<Label>().Any(c => c.Visible && c.Text == "Finishes the next day"),
                 "schedule restores the local finish time and shows overnight rollover");
                finish.Value = DateTime.Today.AddHours(7).AddMinutes(30);
                FindButton(schedule, "Save schedule").PerformClick();
                check(schedule.Result.FinishMinute == 450 && schedule.Result.Days == TimerRepeat.WorkDays, "schedule editor saves the selected finish time");
            }

            using (var beep = NotificationAudio.CreateWave(NotificationSound.DoubleBeep))
            using (var alarm = NotificationAudio.CreateWave(NotificationSound.Alarm))
            using (var player = new System.Media.SoundPlayer(beep))
            {
                player.Load();
                check(player.IsLoadCompleted && alarm.Length != beep.Length, "sound presets are separate playable wave streams");
            }
            check(Descendants(tabs.TabPages[5]).OfType<NotificationSoundSelector>().Count() == 2, "settings expose separate alert and status sounds");

            toggle.PerformClick();
            check(!Selected().Running, "primary timer action pauses");
            toggle.PerformClick();
            check(Selected().Running, "primary timer action resumes");
            Preset(365, 0, 0);
            timerName.Text = "UI regression timer";
            CreateTimer(false);
            check(Selected().Name == "UI regression timer" && !Selected().Running && Selected().FreezeWhenPaused, "create paused duration timer selects it in freeze mode");
            Selected().Extend(TimeSpan.FromDays(366), DateTime.UtcNow);
            check(Selected().Remaining(DateTime.UtcNow).TotalDays == 731, "extend selected timer beyond one year");
            dateRadio.Checked = true;
            target.Value = DateTime.Now.AddDays(10);
            finishTime.Value = DateTime.Now;
            CreateTimer(true);
            check(Selected().Running && Selected().Remaining(DateTime.UtcNow).TotalDays > 9.99, "date mode creates a running countdown");

            tabs.SelectedIndex = 2;
            check(reminderGrid.Columns[2].Visible, "reminders grid displays next occurrence column");
            foreach (string kind in new[] { "Once", "Daily", "Weekdays", "Weekly", "Interval" })
            {
                recurrence.SelectedItem = kind;
                check(onceFields.Visible == (kind == "Once") && weeklyFields.Visible == (kind == "Weekly") && intervalFields.Visible == (kind == "Interval") && timeFields.Visible == (kind == "Daily" || kind == "Weekly" || kind == "Weekdays"), "only relevant fields appear for " + kind);
                int count = state.Reminders.Count;
                AddReminder();
                check(state.Reminders.Count == count + 1, "schedule creation: " + kind);
            }

            tabs.SelectedIndex = 1;
            watchToggle.PerformClick();
            check(watch.IsRunning, "stopwatch primary action starts");
            lapName.Text = "Calibration";
            FindButton(tabs.SelectedTab, "Mark lap").PerformClick();
            check(state.Laps.Last().EndsWith("  |  Calibration"), "new lap name");
            lapList.SelectedIndex = lapList.Items.Count - 1;
            lapName.Text = "Measurement";
            FindButton(tabs.SelectedTab, "Rename selected lap").PerformClick();
            check(state.Laps.Last().EndsWith("  |  Measurement") && !state.Laps.Last().Contains("Calibration"), "rename selected lap");
            watchToggle.PerformClick();
            check(!watch.IsRunning, "stopwatch primary action pauses");

            TimeSpan calendarTail;
            check(IntervalColumn.CalendarDifference(new DateTime(2024, 2, 29), new DateTime(2025, 2, 28), out calendarTail) == "1 yr" && calendarTail == TimeSpan.Zero, "leap-year anniversary omits zero months and days");
            check(IntervalColumn.CalendarDifference(new DateTime(2025, 1, 31), new DateTime(2025, 2, 28), out calendarTail) == "1 mo", "short-month anniversary omits zero years and days");
            check(IntervalColumn.CalendarDifference(new DateTime(2025, 1, 7), new DateTime(2025, 4, 16, 2, 5, 0), out calendarTail) == "3 mo  9 d" && calendarTail == new TimeSpan(2, 5, 0), "calendar shows only relevant units");
            using (var column = new IntervalColumn("Calendar test", false) { Mode = 1 })
            {
                var local = new DateTime(2025, 2, 1, 12, 0, 0, DateTimeKind.Local);
                column.Display(local.ToUniversalTime(), local.AddDays(1).AddHours(2).ToUniversalTime());
                var labels = column.Controls.OfType<Label>().ToList();
                check(labels[1].Text == "1 day" && labels[0].Text == "2 h", "day-only calendar interval does not repeat the day");
                column.Display(local.ToUniversalTime(), local.AddMinutes(25).ToUniversalTime());
                check(labels[1].Text == "00:25:00", "sub-day calendar interval shows the clock");
            }

            var baseline = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var probe = Countdown.Create("History", TimeSpan.FromDays(5), baseline);
            probe.Start(baseline);
            probe.Pause(baseline.AddDays(1));
            probe.Start(baseline.AddDays(3));
            probe.SetDeadline(baseline.AddDays(10), baseline.AddDays(4));
            check(probe.StartedUtc == baseline && probe.DueUtc == baseline.AddDays(10), "deadline change preserves first start");
            probe.CheckDue(baseline.AddDays(11));
            check(probe.ElapsedEnd(baseline.AddDays(11)) == baseline.AddDays(10), "completed elapsed freezes");

            var pair = state.Timers.Take(2).ToList();
            var ids = pair.Select(t => t.Id).ToList();
            state.PopupConfigured = true;
            state.PopupTimerIds = ids;
            state.SeparatePopups = false;
            BeginInvoke((Action)(() =>
            {
                var picker = Application.OpenForms.OfType<PopupPicker>().Single();
                FindButton(picker, "Show popups").PerformClick();
            }));
            ChoosePopups();
            check(popups.Count == 1 && popups[0].Ids.Count() == 2, "combined popup contains both chosen IDs");
            var other = state.Timers.Last();
            long original = other.DurationTicks;
            bool wasRunning = pair[0].Running;
            PopupAction(ids[0], false);
            check(pair[0].Running != wasRunning && other.DurationTicks == original, "popup controls target pinned timer");
            ShowPopups(ids, true);
            check(popups.Count == 2 && popups.All(window => window.Ids.Count() == 1), "separate mode opens one window per ID");
            popups[0].Close();
            check(popups.Count == 1, "closing one separate popup keeps other open");
            state.Timers.Remove(pair[1]);
            RefreshPopups();
            check(popups.Count == 0, "removing timer closes orphan popup");
            ShowPopups(new List<string>(), false);
            check(popups.Count == 0 && state.PopupConfigured, "clearing selection closes all");
            ShowPopups(state.Timers.Take(2).Select(t => t.Id).ToList(), true);
            popups[0].Close();
            popups[0].SetPreset(PopupLayout.LargeDigits);
            var expected = state.OpenWindows.Single();
            var previousSize = popups[0].Size;
            var popupMinimum = popups[0].MinimumSize;
            closingLayout = true;
            ClosePopups();
            closingLayout = false;
            RestorePopupLayout();
            check(popups.Count == 1 && popups[0].Ids.SequenceEqual(expected.Ids), "restore only windows open at exit");
            check(popups[0].Preset == PopupLayout.LargeDigits, "restore the preset chosen directly on the timer popup");
            check(expected.Width == previousSize.Width && expected.Height == previousSize.Height && expected.Monitor.Length > 0, "save popup dimensions and display");
            var area = new Rectangle(1280, 0, 1920, 1080);
            expected.X = 350;
            expected.Y = 120;
            var restored = RestoredBounds(expected, area, popupMinimum);
            check(restored.Location == new Point(1630, 120) && restored.Size == previousSize, "restore monitor-relative position and size");
            expected.X = 99999;
            check(area.Contains(RestoredBounds(expected, area, popupMinimum)), "restore within available monitor");
            ClosePopups();

            tabs.SelectedIndex = 2;
            var originalReminder = SelectedReminder();
            var countBefore = state.Reminders.Count;
            BeginReminderEdit();
            reminderName.Text = "Edited schedule";
            recurrence.SelectedItem = "Weekly";
            weekday.SelectedIndex = 4;
            AddReminder();
            var edited = state.Reminders.Single(r => r.Id == originalReminder.Id);
            check(countBefore == state.Reminders.Count && edited.Name == "Edited schedule" && edited.Kind == "Weekly" && edited.Weekday == 4, "edit reminder in place");

            tabs.SelectedIndex = 0;
            var originalTimer = Selected();
            string timerId = originalTimer.Id;
            BeginInvoke((Action)(() =>
            {
                var options = Application.OpenForms.OfType<TimerOptions>().Single();
                ChangeTimerOptionsForCheck(options);
                FindButton(options, "Save changes").PerformClick();
            }));
            EditTimerAtRow(timerGrid.CurrentCell.RowIndex);
            check(Selected().TrackerId == state.Trackers[0].Id && trackerSummary.Text.Contains("Reading List"), "timer can show a selected tracker summary");
            check(Selected().Id == timerId && Selected().Name == "Renamed timer" && Selected().WeekAlert && Selected().DayAlert, "edit timer and enable deadline alerts");

            var testNotice = new Notice { Title = "A & B", Message = "Status <pending>", TimeUtc = DateTime.UtcNow };
            state.History.Add(testNotice);
            RefreshHistory();
            tabs.SelectedIndex = 4;
            historyGrid.CurrentCell = historyGrid.Rows[0].Cells[0];
            historyGrid.Rows[0].Selected = true;
            historySnooze.SelectedItem = "30 min";
            FindButton(tabs.SelectedTab, "Snooze selected").PerformClick();
            check(state.Snoozes.Last().Message == testNotice.Message && (state.Snoozes.Last().DueUtc - DateTime.UtcNow).TotalMinutes > 29.9, "snooze one notification from Activity");
            var toast = new System.Xml.XmlDocument();
            toast.LoadXml(WindowsNotice.Content(testNotice.Title, testNotice.Message));
            check(toast.SelectSingleNode("/toast/visual/binding/text").InnerText == testNotice.Title &&
             toast.SelectSingleNode("/toast/actions/action").Attributes["arguments"].Value == WindowsNotice.OpenActivity,
             "native notification escapes timer text and links to Activity");

            using (var picker = new PopupPicker(state.Timers, state.Timers.Take(2).Select(t => t.Id), false, PopupLayout.Compact))
            {
                check(picker.LayoutChoice == PopupLayout.Compact, "picker shows saved layout");
                Descendants(picker).OfType<RadioButton>().Single(b => b.AccessibleName == "Large popup layout").Checked = true;
                check(picker.LayoutChoice == PopupLayout.LargeDigits && !picker.Separate, "layout and grouping are independent");
            }
            var one = state.Timers.Take(1).ToList();
            using (var tiny = new TimerPopup(one, id => { }, id => { }, () => { }, PopupLayout.Tiny))
            using (var compact = new TimerPopup(one, id => { }, id => { }, () => { }, PopupLayout.Compact))
            using (var large = new TimerPopup(one, id => { }, id => { }, () => { }, PopupLayout.LargeDigits))
            {
                check(tiny.ClientSize.Height <= 65 * tiny.OverlayScale && tiny.Height < compact.Height && compact.Height < large.Height, "tiny popup fits a single row");
                check(new[] { tiny, compact, large }.All(widget => widget.FormBorderStyle == FormBorderStyle.None), "all popup variants are borderless");
                using (var lowOpacity = new TimerPopup(one, id => { }, id => { }, () => { }, PopupLayout.Compact, 45, true))
                using (var blend = lowOpacity.CreateOverlayImage())
                {
                    lowOpacity.Location = new Point(-20000, -20000);
                    lowOpacity.Show();
                    check(lowOpacity.PublishOverlay() && (GetOverlayWindowStyle(lowOpacity.Handle) & 0x80020) == 0x80020, "Windows accepts layered compact paint with click-through");
                    check(blend.GetPixel((int)(275 * lowOpacity.OverlayScale), (int)(43 * lowOpacity.OverlayScale)).A < 180, "compact background is translucent");
                    int opaque = 0;
                    for (int y = blend.Height / 2; y < blend.Height - 5; y++)
                        for (int x = 10; x < blend.Width / 2; x++)
                            if (blend.GetPixel(x, y).A == 255)
                                opaque++;
                    check(opaque > 30, "compact countdown text stays opaque");
                }
            }
            using (var picker = new PopupPicker(state.Timers, one.Select(t => t.Id), false, PopupLayout.Tiny, 65, true))
            {
                check(picker.OpacityPercent == 65 && picker.ClickThrough, "picker restores opacity and click-through");
            }
            foreach (PopupLayout layout in Enum.GetValues(typeof(PopupLayout)))
            {
                using (var overlay = new TimerPopup(one, id => { }, id => { }, () => { }, layout, 65, true))
                using (var pixels = overlay.CreateOverlayImage())
                {
                    overlay.Location = new Point(-20000, -20000);
                    overlay.Show();
                    check(overlay.PublishOverlay() && (GetOverlayWindowStyle(overlay.Handle) & 0x80020) == 0x80020, layout + " publishes with click-through");
                    check(pixels.GetPixel(pixels.Width - 10, (int)(42 * overlay.OverlayScale)).A < 200, layout + " background opacity applies");
                    check(pixels.GetPixel(0, 0).A == 0, layout + " has transparent rounded corners");
                }
            }
            using (var opaqueOverlay = new TimerPopup(one, id => { }, id => { }, () => { }, PopupLayout.Tiny, 100, true))
                check((GetOverlayWindowStyle(opaqueOverlay.Handle) & 0x80020) == 0x80020, "click-through also works with full opacity");

            foreach (PopupLayout layout in Enum.GetValues(typeof(PopupLayout)))
            {
                var rows = state.Timers.Take(2).ToList();
                string paused = null, extended = null;
                using (var widget = new TimerPopup(rows, id => paused = id, id => extended = id, () => { }, layout))
                {
                    Func<int, Point> center = button => { var rect = widget.ButtonBounds(0, button); return new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2); };
                    check(widget.InvokeOverlayAction(center(0)) && paused == rows[0].Id, layout + " pause button targets the correct timer");
                    check(widget.InvokeOverlayAction(center(1)) && extended == rows[0].Id, layout + " extend button targets the correct timer");
                    PopupLayout next = (PopupLayout)(((int)layout + 1) % 3);
                    using (var sizeMenu = widget.BuildSizeMenu())
                    {
                        check(sizeMenu.Items.Cast<ToolStripMenuItem>().Select(item => item.Text).SequenceEqual(new[] { "Tiny", "Medium", "Large" }) &&
                         ((ToolStripMenuItem)sizeMenu.Items[(int)layout]).Checked, layout + " size menu exposes all three presets and the current selection");
                        sizeMenu.Items[(int)next].PerformClick();
                    }
                    check(widget.Preset == next && widget.Ids.SequenceEqual(rows.Select(t => t.Id)) && widget.ClientRectangle.Contains(widget.ButtonBounds(0, 3)),
                     layout + " changes size in place and keeps the selected timers and controls");
                    bool running = rows[0].Running;
                    check(widget.InvokeOverlayAction(center(2)) && widget.Ids.SequenceEqual(new[] { rows[1].Id }) && rows[0].Running == running,
                     layout + " hides a row without changing its timer");
                }
            }

            tabs.SelectedIndex = 1;
            stopwatchLaunch.PerformClick();
            var stopwatch = stopwatchPopup;
            check(stopwatch != null && stopwatch.PublishOverlay(), "open a layered stopwatch popup from the Stopwatch tab");
            Func<TimerPopup, int, Point> stopwatchButton = (widget, button) =>
            {
                var bounds = widget.ButtonBounds(0, button);
                return new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            };
            int lapsBefore = state.Laps.Count;
            if (watch.IsRunning)
                ToggleStopwatch();
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 1));
            check(state.Laps.Count == lapsBefore, "a paused stopwatch popup cannot create a lap");
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 0));
            tabs.SelectedIndex = 0;
            check(watch.IsRunning && fast.Enabled, "stopwatch popup keeps updating outside the Stopwatch tab");
            lapName.Text = "Popup lap";
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 1));
            check(state.Laps.Count == lapsBefore + 1 && state.Laps.Last().EndsWith("Popup lap") && lapList.Items.Count == state.Laps.Count,
             "mark a named lap on the same stopwatch from the popup");
            using (var sizes = stopwatch.BuildSizeMenu())
                sizes.Items[(int)PopupLayout.Tiny].PerformClick();
            check(stopwatch.Preset == PopupLayout.Tiny && state.StopwatchWindow.Style == "Tiny", "stopwatch popup size is saved in place");
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 0));
            check(!watch.IsRunning && !fast.Enabled, "pausing from the stopwatch popup stops updates");
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 0));
            stopwatch.InvokeOverlayAction(stopwatchButton(stopwatch, 2));
            check(stopwatchPopup == null && watch.IsRunning && !fast.Enabled && state.StopwatchWindow == null, "hiding the stopwatch popup leaves the stopwatch running");
            ShowStopwatchPopup();
            closingLayout = true;
            stopwatchPopup.Close();
            closingLayout = false;
            RestorePopupLayout();
            check(stopwatchPopup != null && stopwatchPopup.Preset == PopupLayout.Tiny, "restore an open stopwatch popup at its last size");
            stopwatchPopup.Close();
            ToggleStopwatch();

            var statusTimer = Selected();
            statusTimer.StatusOnWake = statusTimer.StatusOnStartup = true;
            statusTimer.Start(DateTime.UtcNow);
            statusTimer.StatusChime = false;
            check(PowerNotices(true, DateTime.UtcNow).Any(n => n.Message.StartsWith(statusTimer.Name) && !n.SoftSound), "startup status honors the sound setting");
            check(PowerNotices(false, DateTime.UtcNow).Any(n => n.Message.StartsWith(statusTimer.Name)), "wake status includes running countdowns");
            statusTimer.Reset();
            check(!PowerNotices(false, DateTime.UtcNow).Any(n => n.Message.StartsWith(statusTimer.Name)), "never-started timers do not report on wake");
            using (var timerSettings = new TimerOptions(statusTimer, state.AlertSound, PreviewNotificationSound, state.Trackers))
                RenderWindow(timerSettings, Path.Combine(folder, "Timer settings.png"));
            using (var options = new StatusOptions(statusTimer))
                RenderWindow(options, Path.Combine(folder, "Status notifications.png"));
            using (var timeEditor = new ScheduleEditor(new StatusSchedule()))
                RenderWindow(timeEditor, Path.Combine(folder, "Status time.png"));

            // Verify grid header selection colors never revert to OS highlight blue
            foreach (var gridEntry in new[] { Tuple.Create("timerGrid", timerGrid), Tuple.Create("reminderGrid", reminderGrid), Tuple.Create("historyGrid", historyGrid) })
            {
                var header = gridEntry.Item2.ColumnHeadersDefaultCellStyle;
                check(header.SelectionBackColor == header.BackColor && header.SelectionForeColor == header.ForeColor,
                    gridEntry.Item1 + " column header selection matches header background and foreground");
                check(UI.ContrastRatio(header.ForeColor, header.BackColor) >= 4.5,
                    gridEntry.Item1 + " column header meets WCAG AA contrast");
            }

            // Sweep all 10 (Light/Dark x 5 Accent) combinations for live propagation and WCAG contrast
            foreach (var mode in new[] { AppThemeMode.Light, AppThemeMode.Dark })
            {
                foreach (var preset in UI.Accents)
                {
                    state.ThemeMode = mode;
                    state.AccentArgb = preset.Primary.ToArgb();
                    ApplyAppearance();
                    string label = mode + "/" + preset.Name;

                    check(UI.Teal == preset.Primary && UI.IsDark == (mode == AppThemeMode.Dark), label + " activates expected mode and accent");
                    foreach (var g in new[] { timerGrid, reminderGrid, historyGrid })
                    {
                        check(g.DefaultCellStyle.SelectionBackColor == UI.SelectionBg &&
                              g.DefaultCellStyle.SelectionForeColor == UI.SelectionFg &&
                              g.ColumnHeadersDefaultCellStyle.SelectionBackColor == UI.GridHeaderBg &&
                              g.ColumnHeadersDefaultCellStyle.SelectionForeColor == UI.GridHeaderFg,
                            label + " updates grid selection and header styles");
                    }
                    check(clock.ForeColor == UI.BrightAccent && swLabel.ForeColor == UI.BrightAccent, label + " updates clock and stopwatch accents");
                    check(editor.BackColor == UI.CardBg && editor.ForeColor == UI.Green, label + " updates New timer dialog surfaces");

                    check(UI.ContrastRatio(UI.ContrastTextOn(UI.Teal), UI.Teal) >= 4.5, label + " primary button contrast >= 4.5");
                    check(UI.ContrastRatio(UI.Green, UI.ButtonBg) >= 4.5, label + " secondary button contrast >= 4.5");
                    check(UI.ContrastRatio(UI.Green, UI.CardBg) >= 7.0, label + " card text contrast >= 7.0");
                    check(UI.ContrastRatio(UI.Muted, UI.CardBg) >= 4.5, label + " muted text contrast >= 4.5");
                    check(UI.ContrastRatio(UI.GridHeaderFg, UI.GridHeaderBg) >= 4.5, label + " grid header contrast >= 4.5");
                    check(UI.ContrastRatio(UI.SelectionFg, UI.SelectionBg) >= 4.5, label + " grid selection contrast >= 4.5");
                    check(UI.ContrastRatio(UI.BrightAccent, UI.HeroSurface) >= 4.5, label + " hero accent contrast >= 4.5");
                    check(UI.ContrastRatio(UI.HeroBrightText, UI.HeroSurface) >= 7.0, label + " hero title contrast >= 7.0");
                    check(UI.ContrastRatio(UI.HeroCaption, UI.HeroSurface) >= 4.5, label + " hero caption contrast >= 4.5");
                    check(UI.ContrastRatio(Color.White, UI.NavSelectedBg) >= 4.5, label + " sidebar active nav contrast >= 4.5");
                }
            }

            // Confirm an open floating overlay repaints cleanly on theme switch
            ShowPopups(state.Timers.Take(1).Select(t => t.Id).ToList(), true);
            state.ThemeMode = AppThemeMode.Dark;
            state.AccentArgb = UI.Accents[2].Primary.ToArgb(); // Violet
            ApplyAppearance();
            check(popups.Count == 1 && popups[0].PublishOverlay(), "open floating popup refreshes on live theme change");
            ClosePopups();

            // Render Dark + Violet and Light + Violet theme captures for visual QA
            Action<int, string> captureTab = (tabIndex, fileName) =>
            {
                tabs.SelectedIndex = tabIndex;
                UpdateNavigation();
                PerformLayout();
                tabs.PerformLayout();
                using (var bitmap = new Bitmap(Width, Height))
                {
                    DrawToBitmap(bitmap, new Rectangle(Point.Empty, Size));
                    bitmap.Save(Path.Combine(folder, fileName), System.Drawing.Imaging.ImageFormat.Png);
                }
            };
            captureTab(0, "Timers-Dark-Violet.png");
            captureTab(5, "Settings-Dark-Violet.png");
            using (var darkEdit = new TimerOptions(Selected(), state.AlertSound, PreviewNotificationSound, state.Trackers))
                RenderWindow(darkEdit, Path.Combine(folder, "Edit-Timer-Dark-Violet.png"));
            using (var darkTracker = new TrackerWindow(state.Trackers, state.Trackers[0].Id, () => { }))
                RenderWindow(darkTracker, Path.Combine(folder, "Trackers-Dark-Violet.png"));

            state.ThemeMode = AppThemeMode.Light;
            state.AccentArgb = UI.Accents[2].Primary.ToArgb(); // Violet
            ApplyAppearance();
            captureTab(0, "Timers-Light-Violet.png");

            state.ThemeMode = AppThemeMode.Light;
            state.AccentArgb = 0;
            ApplyAppearance();

            tabs.SelectedIndex = 0;
            check(timerGrid.Columns.OfType<DataGridViewButtonColumn>().Single().Text == "Edit" &&
             !Descendants(tabs.SelectedTab).OfType<Button>().Any(button => button.Text == "Options"), "each timer row has one Edit action");

            TrackerDefinition custom;
            using (var designer = new TrackerDesignDialog(null))
            {
                designer.Show();
                Descendants(designer).OfType<TextBox>().Single(input => input.AccessibleName == "Tracker name").Text = "Training";
                var pages = Descendants(designer).OfType<TabControl>().Single();
                pages.SelectedTab = pages.TabPages.Cast<TabPage>().Single(page => page.Text == "Fields");
                FindButton(designer, "Add field").PerformClick();
                var fields = Descendants(pages.SelectedTab).OfType<DataGridView>().Single();
                fields.CancelEdit();
                fields.Rows[0].Cells[0].Value = "Distance";
                fields.Rows[0].Cells[1].Value = TrackerFieldType.Number.ToString();
                FindButton(designer, "Save tracker").PerformClick();
                custom = designer.Result;
                check(custom != null && custom.Name == "Training" && custom.Fields.Single().Type == TrackerFieldType.Number,
                 "create a tracker with a custom typed field");
            }
            using (var record = new TrackerRecordEditor(custom, null))
            {
                record.Show();
                var inputs = Descendants(record).OfType<TextBox>();
                inputs.Single(input => input.AccessibleName == "Title").Text = "Morning run";
                inputs.Single(input => input.AccessibleName == "Distance").Text = "12";
                FindButton(record, "Save record").PerformClick();
                check(record.Result != null && record.Result.History.Count == 1 && record.Result.ValueFor(custom.Fields[0].Id) == "12",
                 "record editor stores a custom number and its first update");
                custom.Records.Add(record.Result);
            }
            using (var designer = new TrackerDesignDialog(custom))
            {
                designer.Show();
                var pages = Descendants(designer).OfType<TabControl>().Single();
                pages.SelectedTab = pages.TabPages.Cast<TabPage>().Single(page => page.Text == "Fields");
                var fields = Descendants(pages.SelectedTab).OfType<DataGridView>().Single();
                fields.CancelEdit();
                fields.Rows[0].Cells[0].Value = "Distance in km";
                fields.Rows[0].Cells[2].Value = false;
                FindButton(designer, "Save tracker").PerformClick();
                check(designer.Result != null && designer.Result.Fields[0].Name == "Distance in km" && !designer.Result.Fields[0].Visible &&
                 designer.Result.Records[0].ValueFor(designer.Result.Fields[0].Id) == "12", "renaming and hiding a field retains record data");
            }

            var areaSmall = new Rectangle(0, 0, 1000, 700);
            check(areaSmall.Contains(InitialBounds(areaSmall, new Size(1525, 1062))), "window fits a smaller monitor automatically");
            foreach (var c in Descendants(tabs.SelectedTab).OfType<Label>().Where(c => c.Parent is IntervalColumn))
                c.Font = new Font(c.Font.FontFamily, c.Font.Size * 1.25f, c.Font.Style);
            ReflowTimerPage();
            check(leftTime.Height >= leftTime.ContentHeight && usedTime.Height >= usedTime.ContentHeight, "scaled countdown text fits its rows");
            actionHost.PerformLayout();
            FitTimerActions();
            timerActions.PerformLayout();
            check(timerActions.Controls.Cast<Control>().All(c => c.Width >= TextRenderer.MeasureText(c.Text, c.Font).Width), "timer action labels fit their buttons");
            check(leftTime.Controls.OfType<Label>().OrderBy(c => c.Top).ElementAt(1).Bottom == usedTime.Controls.OfType<Label>().OrderBy(c => c.Top).ElementAt(1).Bottom, "both countdown values share a baseline");
            check(PreferredWindowSize(144) == new Size(1980, 1320), "default window dimensions scale with DPI");
            using (var popup = new TimerPopup(state.Timers.Take(1).ToList(), id => { }, id => { }, () => { }, PopupLayout.Tiny))
            {
                var first = popup.ButtonBounds(0, 0);
                var hide = popup.ButtonBounds(0, 2);
                check(first.Top >= 9 && popup.Height - first.Bottom >= 9 && popup.Width - hide.Right >= 13, "Tiny controls keep outer margins");
            }
            check(!state.KeepAwake && !state.Topmost, "render checks preserve power/window defaults");
            check(!state.CheckForUpdatesOnStartup, "update checks stay offline by default");
            check(FindButton(tabs.TabPages[5], "Check for updates") != null, "settings expose manual update check control");
            File.WriteAllLines(Path.Combine(folder, "UI-validation.txt"), results);
        }

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr window, int index);
        static int GetOverlayWindowStyle(IntPtr handle)
        {
            return GetWindowLong(handle, -20);
        }

        static IEnumerable<Control> Descendants(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                yield return child;
                foreach (var inner in Descendants(child))
                    yield return inner;
            }
        }

        static void ChangeTimerOptionsForCheck(Form options)
        {
            Descendants(options).OfType<TextBox>().Single(input => input.AccessibleName == "Timer name").Text = "Renamed timer";
            Descendants(options).OfType<ComboBox>().Single(input => input.AccessibleName == "Linked tracker").SelectedIndex = 1;
            foreach (var box in Descendants(options).OfType<CheckBox>().Where(c => c.Text.StartsWith("One ")))
                box.Checked = true;
        }

        static Button FindButton(Control control, string text)
        {
            foreach (Control child in control.Controls)
            {
                if (child is Button && child.Text == text)
                    return (Button)child;
                var found = FindButton(child, text);
                if (found != null)
                    return found;
            }
            return null;
        }

        static void RenderWindow(Form form, string path)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-20000, -20000);
            form.ShowInTaskbar = false;
            form.Show();
            form.PerformLayout();
            using (var image = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
                image.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            form.Hide();
        }
    }
}
