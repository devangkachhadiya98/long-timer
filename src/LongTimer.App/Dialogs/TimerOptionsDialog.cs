using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    internal class TimerOptions : Form
    {
        readonly Countdown targetTimer;
        readonly TabControl sections;
        readonly TextBox name;
        readonly CheckBox day, week;
        readonly Label bannerPrimary, bannerSecondary, timingPreview, pauseHint, deadlineNote;
        readonly RadioButton keepTiming, addTime, setDuration, setDeadline;
        readonly NumericUpDown addDays, addHours, addMinutes, addSeconds;
        readonly NumericUpDown durDays, durHours, durMinutes, durSeconds;
        readonly DateTimePicker date, localTime;
        readonly FlowLayoutPanel addRow, durationRow, deadlineRow;
        readonly ComboBox pause, track;
        readonly TimerRepeatOptions schedule;
        readonly StatusOptions updates;
        readonly TimerActivityOptions activities;
        readonly BreakReminderOptions breaksEditor;
        readonly int initialPauseIndex;
        bool userChangedPause, syncingPause;

        internal bool DeleteRequested
        {
            get; private set;
        }

        public TimerOptions(Countdown timer, NotificationSound appSound, Action<NotificationSound> previewSound, IList<TrackerDefinition> trackers)
        {
            targetTimer = timer;
            Text = "Edit timer";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(650, 635);
            Padding = new Padding(16);
            ShowInTaskbar = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;

            sections = new ThemedTabControl { Dock = DockStyle.Fill };
            var timing = new TabPage("Timer") { BackColor = UI.CardBg };
            var schedulePage = new TabPage("Repeat") { BackColor = UI.CardBg };
            var alerts = new TabPage("Alerts") { BackColor = UI.CardBg };
            var updatesPage = new TabPage("Status updates") { BackColor = UI.CardBg };
            var activitiesPage = new TabPage("Activities") { BackColor = UI.CardBg };
            sections.TabPages.AddRange(new[] { timing, schedulePage, alerts, updatesPage, activitiesPage });
            Controls.Add(sections);

            schedule = new TimerRepeatOptions(timer.Repeat, TimeSpan.FromTicks(timer.DurationTicks), true, true);
            updates = new StatusOptions(timer, true);
            activities = new TimerActivityOptions(timer.Activities, true);
            Embed(schedulePage, schedule);
            Embed(updatesPage, updates);
            Embed(activitiesPage, activities);

            // Tab 1: Timer (Status banner, Name, Timing, Pause mode, Tracker)
            var basics = UI.Stack();
            basics.Padding = new Padding(16, 12, 12, 6);
            timing.Controls.Add(basics);

            var banner = new Panel
            {
                BackColor = UI.CardAltBg,
                Width = 572,
                Padding = new Padding(12, 8, 12, 8),
                Margin = new Padding(0, 0, 0, 8),
                AutoSize = true,
                MinimumSize = new Size(572, 0),
                MaximumSize = new Size(572, 0)
            };
            UI.SetSurface(banner, SurfaceRole.CardAlt);
            var bannerLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                BackColor = UI.CardAltBg,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            UI.SetSurface(bannerLayout, SurfaceRole.CardAlt);
            bannerPrimary = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = UI.Green,
                UseMnemonic = false,
                Margin = new Padding(0, 0, 0, 2)
            };
            UI.SetTone(bannerPrimary, LabelTone.Primary);
            bannerSecondary = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9),
                ForeColor = UI.Muted,
                UseMnemonic = false,
                Margin = Padding.Empty
            };
            UI.SetTone(bannerSecondary, LabelTone.Muted);
            bannerLayout.Controls.Add(bannerPrimary);
            bannerLayout.Controls.Add(bannerSecondary);
            banner.Controls.Add(bannerLayout);
            basics.Controls.Add(banner);

            name = new TextBox { Text = timer.Name, MaxLength = 80 };
            basics.Controls.Add(UI.Field("Timer name", name, 380));

            basics.Controls.Add(UI.Label("Timing adjustment", 12));
            keepTiming = new RadioButton { Text = "Keep current timing", Checked = true, AutoSize = true, Margin = new Padding(0, 3, 12, 3) };
            addTime = new RadioButton { Text = "Add time (+)", AutoSize = true, Margin = new Padding(0, 3, 12, 3) };
            setDuration = new RadioButton { Text = "Set new duration", AutoSize = true, Margin = new Padding(0, 3, 12, 3) };
            setDeadline = new RadioButton { Text = "Set finish date & time", UseMnemonic = false, AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
            var modeRow = UI.Row(keepTiming, addTime, setDuration, setDeadline);
            modeRow.WrapContents = true;
            modeRow.MaximumSize = new Size(572, 0);
            basics.Controls.Add(modeRow);

            addDays = UI.Number(1000000, 0, 92);
            addHours = UI.Number(23, 0, 76);
            addMinutes = UI.Number(59, 5, 76);
            addSeconds = UI.Number(59, 0, 76);
            addRow = UI.Row(
                UI.Field("Days", addDays, 92),
                UI.Field("Hours", addHours, 76),
                UI.Field("Minutes", addMinutes, 76),
                UI.Field("Seconds", addSeconds, 76));
            addDays.AccessibleName = "Add days";
            addHours.AccessibleName = "Add hours";
            addMinutes.AccessibleName = "Add minutes";
            addSeconds.AccessibleName = "Add seconds";
            addRow.Visible = false;
            basics.Controls.Add(addRow);

            var currentDuration = TimeSpan.FromTicks(timer.DurationTicks);
            durDays = UI.Number(1000000, currentDuration.Days, 92);
            durHours = UI.Number(23, currentDuration.Hours, 76);
            durMinutes = UI.Number(59, currentDuration.Minutes, 76);
            durSeconds = UI.Number(59, currentDuration.Seconds, 76);
            durationRow = UI.Row(
                UI.Field("Days", durDays, 92),
                UI.Field("Hours", durHours, 76),
                UI.Field("Minutes", durMinutes, 76),
                UI.Field("Seconds", durSeconds, 76));
            durDays.AccessibleName = "Days";
            durHours.AccessibleName = "Hours";
            durMinutes.AccessibleName = "Minutes";
            durSeconds.AccessibleName = "Seconds";
            durationRow.Visible = false;
            basics.Controls.Add(durationRow);

            var now = DateTime.UtcNow;
            var finish = (timer.HasFixedFinish ? timer.DueUtc : now.Add(timer.Remaining(now))).ToLocalTime();
            if (finish <= DateTime.Now)
                finish = DateTime.Now.AddMinutes(5);
            date = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = finish };
            localTime = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm:ss", ShowUpDown = true, Value = finish };
            deadlineRow = UI.Row(UI.Field("Finish date", date, 162), UI.Field("Finish time (local)", localTime, 160));
            deadlineRow.Visible = false;
            basics.Controls.Add(deadlineRow);

            timingPreview = UI.Label("", 9);
            timingPreview.Margin = new Padding(0, 0, 0, 4);
            basics.Controls.Add(timingPreview);

            pause = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            pause.Items.AddRange(new[] { "Freeze the countdown", "Keep the finish time fixed" });
            initialPauseIndex = timer.FreezeWhenPaused ? 0 : 1;
            pause.SelectedIndex = initialPauseIndex;
            pauseHint = UI.Label("", 9);
            pauseHint.Margin = new Padding(0, 0, 0, 4);
            pause.SelectedIndexChanged += (o, e) =>
            {
                if (!syncingPause)
                    userChangedPause = true;
                UpdatePauseHint();
            };
            basics.Controls.Add(UI.Field("Pause behavior", pause, 380));
            basics.Controls.Add(pauseHint);

            track = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            track.Items.Add("None");
            foreach (var tracker in trackers)
                track.Items.Add(tracker);
            track.SelectedIndex = Math.Max(0, trackers.ToList().FindIndex(item => item.Id == timer.TrackerId) + 1);
            basics.Controls.Add(UI.Field("Linked tracker", track, 380));

            // Tab 3: Alerts (Finish sound, Deadline notifications, Inline Break reminders)
            var alertsStack = UI.Stack();
            alertsStack.Padding = new Padding(16, 12, 12, 6);
            alerts.Controls.Add(alertsStack);

            var sound = new NotificationSoundSelector(timer.FinishSound, true);
            Func<NotificationSound> effective = () => sound.Tone == NotificationSound.AppDefault ? appSound : sound.Tone;
            var preview = UI.Button("Preview", (o, e) => previewSound(effective()));
            preview.AccessibleName = "Preview timer finish sound";
            preview.Margin = new Padding(0, 26, 0, 0);
            preview.Enabled = effective() != NotificationSound.Silent;
            sound.SelectedIndexChanged += (o, e) => preview.Enabled = effective() != NotificationSound.Silent;
            alertsStack.Controls.Add(UI.Row(UI.Field("Timer finish sound", sound, 214), preview));

            alertsStack.Controls.Add(UI.Label("Deadline notifications", 13));
            week = Choice("One week before the finish", timer.WeekAlert);
            day = Choice("One day before the finish", timer.DayAlert);
            alertsStack.Controls.Add(week);
            alertsStack.Controls.Add(day);
            deadlineNote = UI.Label("", 9);
            deadlineNote.Margin = new Padding(0, 0, 0, 4);
            alertsStack.Controls.Add(deadlineNote);

            alertsStack.Controls.Add(UI.Label("Break reminders", 13));
            breaksEditor = new BreakReminderOptions(timer.Breaks.Select(entry => entry.AfterMinutes), true);
            var breaksHost = new Panel { Width = 568, Height = 205, BackColor = UI.CardBg, Margin = Padding.Empty };
            UI.SetSurface(breaksHost, SurfaceRole.Card);
            Embed(breaksHost, breaksEditor);
            alertsStack.Controls.Add(breaksHost);

            // Event wiring across all tabs
            EventHandler syncAll = (o, e) => RefreshInterconnections();
            keepTiming.CheckedChanged += (o, e) => { if (keepTiming.Checked) RefreshInterconnections(); };
            addTime.CheckedChanged += (o, e) => { if (addTime.Checked) RefreshInterconnections(); };
            setDuration.CheckedChanged += (o, e) => { if (setDuration.Checked) RefreshInterconnections(); };
            setDeadline.CheckedChanged += (o, e) => { if (setDeadline.Checked) RefreshInterconnections(); };
            addDays.ValueChanged += syncAll;
            addHours.ValueChanged += syncAll;
            addMinutes.ValueChanged += syncAll;
            addSeconds.ValueChanged += syncAll;
            durDays.ValueChanged += syncAll;
            durHours.ValueChanged += syncAll;
            durMinutes.ValueChanged += syncAll;
            durSeconds.ValueChanged += syncAll;
            date.ValueChanged += syncAll;
            localTime.ValueChanged += syncAll;
            schedule.ScheduleChanged += syncAll;
            breaksEditor.OffsetsChanged += syncAll;
            updates.OptionsChanged += syncAll;

            // Persistent dialog footer
            var save = UI.Primary("Save changes", (o, e) => Commit(sound));
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            var reset = UI.Button("Reset timer", (o, e) =>
            {
                if (MessageBox.Show(this, "Reset this timer to its full duration and discard any unsaved edits in this dialog?", "Reset timer", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                targetTimer.Reset();
                DialogResult = DialogResult.OK;
            });
            var remove = UI.Button("Delete timer", (o, e) =>
            {
                if (MessageBox.Show(this, "Delete this timer?", "Delete timer", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                DeleteRequested = true;
                DialogResult = DialogResult.OK;
            });

            var footer = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Padding = new Padding(0, 10, 0, 0),
                Margin = Padding.Empty
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var leftActions = UI.Row(save, cancel);
            leftActions.Margin = Padding.Empty;
            var rightActions = UI.Row(reset, remove);
            rightActions.Margin = Padding.Empty;
            rightActions.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            footer.Controls.Add(leftActions, 0, 0);
            footer.Controls.Add(rightActions, 1, 0);

            AcceptButton = save;
            CancelButton = cancel;
            Controls.Add(footer);

            UI.ApplyControlTree(this);
            RefreshInterconnections();
        }

        TimeSpan ReadAddAmount()
        {
            return new TimeSpan((int)addDays.Value, (int)addHours.Value, (int)addMinutes.Value, (int)addSeconds.Value);
        }

        TimeSpan ReadNewDuration()
        {
            return new TimeSpan((int)durDays.Value, (int)durHours.Value, (int)durMinutes.Value, (int)durSeconds.Value);
        }

        DateTime ReadDeadlineUtc()
        {
            var local = DateTime.SpecifyKind(date.Value.Date.Add(localTime.Value.TimeOfDay), DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(local);
        }

        void SuggestPause(int index)
        {
            if (userChangedPause)
                return;
            syncingPause = true;
            pause.SelectedIndex = index;
            syncingPause = false;
            UpdatePauseHint();
        }

        void UpdatePauseHint()
        {
            pauseHint.Text = pause.SelectedIndex == 0
                ? "Pausing stops the clock and saves remaining time until you resume."
                : "Pausing mutes alerts while the target finish date and time stay anchored.";
        }

        void RefreshInterconnections()
        {
            addRow.Visible = addTime.Checked;
            durationRow.Visible = setDuration.Checked;
            deadlineRow.Visible = setDeadline.Checked;

            DateTime now = DateTime.UtcNow;
            TimeSpan currentRemaining = targetTimer.Remaining(now);
            TimeSpan currentDuration = TimeSpan.FromTicks(targetTimer.DurationTicks);
            TimeSpan effectiveDuration = currentDuration;
            TimeSpan effectiveRemaining = currentRemaining;
            DateTime? effectiveFinishUtc = targetTimer.HasFixedFinish ? (DateTime?)targetTimer.DueUtc : null;

            if (keepTiming.Checked)
            {
                SuggestPause(schedule.UsesFixedFinish ? 1 : initialPauseIndex);
                timingPreview.ForeColor = UI.Muted;
                timingPreview.Text = targetTimer.Running
                    ? "No timing change. Remaining: " + Countdown.Format(currentRemaining)
                    : targetTimer.Finished
                        ? "Timer is finished. Switch modes above to extend or restart with new timing."
                        : "No timing change. Remaining: " + Countdown.Format(currentRemaining);
            }
            else if (addTime.Checked)
            {
                SuggestPause(schedule.UsesFixedFinish ? 1 : initialPauseIndex);
                var amount = ReadAddAmount();
                if (amount < TimeSpan.FromSeconds(1) || currentRemaining > Countdown.Maximum - amount)
                {
                    timingPreview.ForeColor = UI.Danger;
                    timingPreview.Text = amount < TimeSpan.FromSeconds(1)
                        ? "Enter at least 1 second to add."
                        : "Adding this amount would exceed the 1,000,000-day limit.";
                }
                else
                {
                    effectiveRemaining = currentRemaining + amount;
                    effectiveDuration = targetTimer.Finished ? amount : TimeSpan.FromTicks(Math.Min(Countdown.Maximum.Ticks, targetTimer.DurationTicks + amount.Ticks));
                    if (effectiveFinishUtc.HasValue)
                        effectiveFinishUtc = now.Add(effectiveRemaining);
                    timingPreview.ForeColor = UI.StatusRunningFg;
                    timingPreview.Text = "Adds " + Countdown.Format(amount) + "  ·  New remaining: " + Countdown.Format(effectiveRemaining);
                }
            }
            else if (setDuration.Checked)
            {
                SuggestPause(schedule.UsesFixedFinish ? 1 : 0);
                var nextDuration = ReadNewDuration();
                if (nextDuration < TimeSpan.FromSeconds(1) || nextDuration > Countdown.Maximum)
                {
                    timingPreview.ForeColor = UI.Danger;
                    timingPreview.Text = "Use a duration from 1 second to 1,000,000 days.";
                }
                else
                {
                    effectiveDuration = nextDuration;
                    effectiveRemaining = nextDuration;
                    effectiveFinishUtc = targetTimer.Running ? (DateTime?)now.Add(nextDuration) : null;
                    schedule.SyncDuration(nextDuration);
                    timingPreview.ForeColor = UI.StatusRunningFg;
                    timingPreview.Text = targetTimer.Running
                        ? "New total duration: " + Countdown.Format(nextDuration) + " (restarts from now)"
                        : "New total duration: " + Countdown.Format(nextDuration);
                }
            }
            else if (setDeadline.Checked)
            {
                SuggestPause(1);
                try
                {
                    var deadline = ReadDeadlineUtc();
                    var span = deadline - now;
                    Countdown.Validate(span);
                    long used = targetTimer.Finished ? 0 : Math.Max(0, targetTimer.DurationTicks - currentRemaining.Ticks);
                    if (used > Countdown.Maximum.Ticks - span.Ticks)
                        throw new ArgumentException("The full timer duration would exceed 1,000,000 days.");
                    effectiveRemaining = span;
                    effectiveDuration = TimeSpan.FromTicks(used + span.Ticks);
                    effectiveFinishUtc = deadline;
                    timingPreview.ForeColor = UI.StatusRunningFg;
                    timingPreview.Text = "Finishes " + deadline.ToLocalTime().ToString("g") + "  ·  " + Countdown.Format(span) + " left";
                }
                catch (ArgumentException ex)
                {
                    timingPreview.ForeColor = UI.Danger;
                    timingPreview.Text = ex.Message;
                }
            }

            if (effectiveFinishUtc == null && schedule.IsRepeating)
                schedule.SyncDuration(effectiveDuration);

            TimeSpan alertBudget = effectiveDuration;
            if (schedule.IsRepeating && schedule.PlannedDuration > alertBudget)
                alertBudget = schedule.PlannedDuration;

            bool allowWeek = alertBudget >= TimeSpan.FromDays(7);
            bool allowDay = alertBudget >= TimeSpan.FromDays(1);
            week.Enabled = allowWeek;
            day.Enabled = allowDay;
            deadlineNote.Text = !allowDay
                ? "Deadline alerts enable when timer duration is at least 1 day."
                : !allowWeek
                    ? "One-week alert requires a duration of at least 7 days."
                    : "Sent once while the timer is running when each threshold is crossed.";

            bannerPrimary.Text = targetTimer.Status + "  ·  " + Countdown.Format(effectiveRemaining) + " remaining  ·  Total " + Countdown.Format(effectiveDuration);
            string finishInfo = effectiveFinishUtc.HasValue
                ? "Finishes " + effectiveFinishUtc.Value.ToLocalTime().ToString("g")
                : targetTimer.HasStarted ? "Paused with frozen remaining time" : "Ready to start";
            string repeatInfo = schedule.IsRepeating ? "  ·  Repeat: " + schedule.SummaryText : "";
            bannerSecondary.Text = finishInfo + repeatInfo;

            breaksEditor.UpdateTimerDuration(alertBudget);
            activities.UpdateTimerWindow(effectiveFinishUtc, effectiveDuration);
            UpdatePauseHint();
        }

        void Commit(NotificationSoundSelector sound)
        {
            if (String.IsNullOrWhiteSpace(name.Text))
            {
                sections.SelectedTab = sections.TabPages[0];
                name.Focus();
                return;
            }
            if (!schedule.ReadSchedule())
            {
                sections.SelectedTab = sections.TabPages[1];
                return;
            }

            var savedAt = DateTime.UtcNow;
            try
            {
                if (setDeadline.Checked)
                {
                    targetTimer.SetDeadline(ReadDeadlineUtc(), savedAt);
                }
                else if (setDuration.Checked)
                {
                    targetTimer.SetDuration(ReadNewDuration(), savedAt);
                }
                else if (addTime.Checked)
                {
                    targetTimer.Extend(ReadAddAmount(), savedAt);
                }
            }
            catch (ArgumentException ex)
            {
                sections.SelectedTab = sections.TabPages[0];
                MessageBox.Show(this, ex.Message, "Edit timer");
                return;
            }

            var linked = track.SelectedItem as TrackerDefinition;
            targetTimer.TrackerId = linked == null ? null : linked.Id;
            targetTimer.FinishSound = sound.Tone;
            targetTimer.Name = name.Text.Trim();
            targetTimer.WeekAlert = week.Checked;
            targetTimer.DayAlert = day.Checked;
            if (!SameSchedule(targetTimer.Repeat, schedule.Result))
                targetTimer.SetRepeat(schedule.Result, savedAt);
            updates.ApplyTo(targetTimer);
            targetTimer.SetActivities(activities.Items, savedAt);
            targetTimer.SetBreaks(breaksEditor.Offsets, savedAt);
            targetTimer.ChangePauseBehavior(pause.SelectedIndex == 0, savedAt);
            DialogResult = DialogResult.OK;
        }

        static void Embed(Control host, Form content)
        {
            content.TopLevel = false;
            content.FormBorderStyle = FormBorderStyle.None;
            content.Dock = DockStyle.Fill;
            host.Controls.Add(content);
            content.Show();
        }

        static bool SameSchedule(TimerRepeat a, TimerRepeat b)
        {
            if (a == null || b == null)
                return a == b;
            return a.Days == b.Days && a.StartMinute == b.StartMinute && a.FinishMinute == b.FinishMinute &&
             a.DurationTicks == b.DurationTicks && a.NotifyAtStart == b.NotifyAtStart;
        }

        static CheckBox Choice(string text, bool value)
        {
            return new CheckBox { AutoSize = true, Text = text, Checked = value, Margin = new Padding(0, 4, 0, 4) };
        }
    }
}
