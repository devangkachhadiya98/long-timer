using System;
using System.Drawing;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class TimerRepeatOptions : Form
    {
        readonly ComboBox repeat;
        readonly CheckBox[] days = new CheckBox[7];
        readonly DateTimePicker startTime, finishTime;
        readonly Control startTimeField, finishTimeField;
        readonly NumericUpDown durationDays, hours, minutes, seconds;
        readonly CheckBox notify, useFinish;
        readonly Label overnight, emptyState, nextRunLabel, error;
        readonly bool canDisable;
        bool syncing, userEditedDuration;

        public event EventHandler ScheduleChanged;

        public TimerRepeat Result
        {
            get; private set;
        }

        public bool IsRepeating => !(canDisable && repeat.SelectedIndex == 4);

        public bool UsesFixedFinish => IsRepeating && useFinish.Checked;

        public TimeSpan PlannedDuration
        {
            get
            {
                if (!IsRepeating)
                    return ReadManualDuration();
                if (useFinish.Checked)
                {
                    int startMin = MinuteOfDay(startTime);
                    int finishMin = MinuteOfDay(finishTime);
                    int span = finishMin - startMin + (finishMin <= startMin ? 1440 : 0);
                    return TimeSpan.FromMinutes(span);
                }
                var duration = ReadManualDuration();
                return duration >= TimeSpan.FromSeconds(1) && duration <= Countdown.Maximum ? duration : TimeSpan.FromMinutes(25);
            }
        }

        public string SummaryText
        {
            get
            {
                if (!IsRepeating)
                    return "";
                int mask = CurrentMask();
                string frequency = mask == TimerRepeat.AllDays ? "Every day" :
                    mask == TimerRepeat.WorkDays ? "Weekdays" :
                    mask == TimerRepeat.Weekend ? "Weekends" : "Selected days";
                if (useFinish.Checked)
                {
                    int s = MinuteOfDay(startTime), f = MinuteOfDay(finishTime);
                    return frequency + " " + FormatMinute(s) + "–" + FormatMinute(f) + (f <= s ? " (next day)" : "");
                }
                return frequency + " at " + FormatMinute(MinuteOfDay(startTime));
            }
        }

        public TimerRepeatOptions(TimerRepeat current, TimeSpan defaultDuration, bool canDisable, bool embedded = false)
        {
            this.canDisable = canDisable;
            Text = "Repeat schedule";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(585, 430);
            Padding = embedded ? new Padding(16, 12, 16, 8) : new Padding(20);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            MaximizeBox = MinimizeBox = false;

            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);
            repeat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            repeat.Items.AddRange(new[] { "Every day", "Weekdays", "Weekends", "Selected days" });
            if (canDisable)
                repeat.Items.Add("Does not repeat");
            int mask = current == null ? TimerRepeat.AllDays : current.Days;
            repeat.SelectedIndex = current == null && canDisable ? 4 : mask == TimerRepeat.AllDays ? 0 : mask == TimerRepeat.WorkDays ? 1 : mask == TimerRepeat.Weekend ? 2 : 3;
            var duration = current == null ? defaultDuration : TimeSpan.FromTicks(current.DurationTicks);
            if (duration < TimeSpan.FromSeconds(1))
                duration = TimeSpan.FromMinutes(25);
            int startMinute = current == null ? 9 * 60 : current.StartMinute;
            int finishMinute = current != null && current.FinishMinute >= 0 ? current.FinishMinute :
             (startMinute + (int)Math.Ceiling(duration.TotalMinutes % 1440)) % 1440;
            startTime = TimePicker(startMinute);
            finishTime = TimePicker(finishMinute);
            startTimeField = UI.Field("Start time (local)", startTime, 140);
            finishTimeField = UI.Field("Finish time (local)", finishTime, 146);
            stack.Controls.Add(UI.Row(UI.Field("Repeat", repeat, 185), startTimeField, finishTimeField));

            emptyState = UI.Label("This timer runs once. Choose a schedule above to start new runs automatically.", 10);
            stack.Controls.Add(emptyState);

            var dayRow = UI.Row();
            dayRow.AutoSize = true;
            dayRow.WrapContents = true;
            dayRow.MaximumSize = new Size(460, 0);
            string[] shortNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            for (int i = 1; i <= 7; i++)
            {
                int day = i % 7;
                days[day] = new CheckBox
                {
                    Text = shortNames[day],
                    AccessibleName = ((DayOfWeek)day).ToString(),
                    AutoSize = true,
                    Checked = (mask & (1 << day)) != 0,
                    Margin = new Padding(2, 6, 8, 6)
                };
                days[day].CheckedChanged += (o, e) => OnRuleChanged();
                dayRow.Controls.Add(days[day]);
            }
            stack.Controls.Add(dayRow);
            useFinish = new CheckBox { Text = "Use a fixed finish time", AutoSize = true, Checked = current != null && current.FinishMinute >= 0 };
            stack.Controls.Add(useFinish);
            overnight = UI.Label("Finishes the next day", 10);
            stack.Controls.Add(overnight);
            durationDays = UI.Number(1000000, duration.Days, 100);
            hours = UI.Number(23, duration.Hours, 77);
            minutes = UI.Number(59, duration.Minutes, 77);
            seconds = UI.Number(59, duration.Seconds, 77);
            var durationLabel = UI.Label("Run duration", 12);
            stack.Controls.Add(durationLabel);
            var length = UI.Row(
                UI.Field("Days", durationDays, 100),
                UI.Field("Hours", hours, 77),
                UI.Field("Minutes", minutes, 77),
                UI.Field("Seconds", seconds, 77));
            durationDays.AccessibleName = "Repeat days";
            hours.AccessibleName = "Repeat hours";
            minutes.AccessibleName = "Repeat minutes";
            seconds.AccessibleName = "Repeat seconds";
            stack.Controls.Add(length);
            notify = new CheckBox { Text = "Notify me when each run starts", AutoSize = true, Checked = current != null && current.NotifyAtStart };
            stack.Controls.Add(notify);
            nextRunLabel = UI.Label("", 10);
            nextRunLabel.ForeColor = UI.StatusRunningFg;
            UI.SetTone(nextRunLabel, LabelTone.Accent);
            stack.Controls.Add(nextRunLabel);
            var hint = UI.Label("A new run replaces any unfinished run.", 9);
            stack.Controls.Add(hint);
            error = UI.Label("", 10);
            error.ForeColor = UI.Danger;
            UI.SetTone(error, LabelTone.Danger);
            stack.Controls.Add(error);
            var save = UI.Primary(canDisable ? "Save schedule" : "Create repeating timer", (o, e) => Accept());
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            if (!embedded)
            {
                stack.Controls.Add(UI.Row(save, cancel));
                AcceptButton = save;
                CancelButton = cancel;
            }
            Controls.Add(stack);

            Action update = () =>
            {
                bool enabled = IsRepeating;
                emptyState.Visible = !enabled;
                startTimeField.Visible = enabled;
                finishTimeField.Visible = enabled && useFinish.Checked;
                dayRow.Visible = enabled && repeat.SelectedIndex == 3;
                useFinish.Visible = enabled;
                overnight.Visible = enabled && useFinish.Checked && MinuteOfDay(finishTime) <= MinuteOfDay(startTime);
                durationLabel.Visible = length.Visible = enabled && !useFinish.Checked;
                notify.Visible = enabled;
                hint.Visible = enabled;
                nextRunLabel.Visible = enabled;
                UpdateNextRunPreview();
                error.Text = "";
                if (!embedded)
                    UI.FitDialogToStack(this, stack);
            };

            EventHandler onDurationChanged = (o, e) =>
            {
                if (!syncing)
                    userEditedDuration = true;
                update();
                OnRuleChanged();
            };

            repeat.SelectedIndexChanged += (o, e) => { update(); OnRuleChanged(); };
            useFinish.CheckedChanged += (o, e) => { update(); OnRuleChanged(); };
            startTime.ValueChanged += (o, e) => { update(); OnRuleChanged(); };
            finishTime.ValueChanged += (o, e) => { update(); OnRuleChanged(); };
            notify.CheckedChanged += (o, e) => OnRuleChanged();
            durationDays.ValueChanged += onDurationChanged;
            hours.ValueChanged += onDurationChanged;
            minutes.ValueChanged += onDurationChanged;
            seconds.ValueChanged += onDurationChanged;

            update();
            UI.ApplyControlTree(this);
            if (!embedded)
                error.TextChanged += (o, e) => UI.FitDialogToStack(this, stack);
            if (!embedded)
                VisibleChanged += (o, e) => UI.FitDialogToStack(this, stack);
        }

        public void SyncDuration(TimeSpan duration)
        {
            if (userEditedDuration || duration < TimeSpan.FromSeconds(1) || duration > Countdown.Maximum)
                return;
            syncing = true;
            try
            {
                durationDays.Value = duration.Days;
                hours.Value = duration.Hours;
                minutes.Value = duration.Minutes;
                seconds.Value = duration.Seconds;
                UpdateNextRunPreview();
            }
            finally
            {
                syncing = false;
            }
        }

        void OnRuleChanged()
        {
            if (!syncing && ScheduleChanged != null)
                ScheduleChanged(this, EventArgs.Empty);
        }

        void UpdateNextRunPreview()
        {
            if (!IsRepeating)
            {
                nextRunLabel.Text = "";
                return;
            }
            int mask = CurrentMask();
            if (mask == 0)
            {
                nextRunLabel.Text = "Select at least one day of the week.";
                return;
            }
            var rule = BuildCandidateRule(mask);
            if (!rule.IsValid())
            {
                nextRunLabel.Text = "Set a run duration from 1 second to 1,000,000 days.";
                return;
            }
            DateTime nextLocal = rule.NextStart(DateTime.UtcNow, TimeZoneInfo.Local).ToLocalTime();
            var span = TimeSpan.FromTicks(rule.PlannedDurationTicks);
            nextRunLabel.Text = "Next run: " + nextLocal.ToString("ddd, dd MMM HH:mm") + "  ·  " + Countdown.Format(span);
        }

        static DateTimePicker TimePicker(int minute)
        {
            return new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "HH:mm",
                ShowUpDown = true,
                Value = DateTime.Today.AddMinutes(minute)
            };
        }

        static int MinuteOfDay(DateTimePicker picker)
        {
            return picker.Value.Hour * 60 + picker.Value.Minute;
        }

        static string FormatMinute(int minute)
        {
            return (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
        }

        TimeSpan ReadManualDuration()
        {
            return new TimeSpan((int)durationDays.Value, (int)hours.Value, (int)minutes.Value, (int)seconds.Value);
        }

        int CurrentMask()
        {
            if (repeat.SelectedIndex == 3)
            {
                int mask = 0;
                for (int day = 0; day < days.Length; day++)
                    if (days[day].Checked)
                        mask |= 1 << day;
                return mask;
            }
            return repeat.SelectedIndex == 0 ? TimerRepeat.AllDays : repeat.SelectedIndex == 1 ? TimerRepeat.WorkDays : TimerRepeat.Weekend;
        }

        TimerRepeat BuildCandidateRule(int mask)
        {
            var duration = ReadManualDuration();
            var next = new TimerRepeat
            {
                Days = mask,
                StartMinute = MinuteOfDay(startTime),
                FinishMinute = useFinish.Checked ? MinuteOfDay(finishTime) : -1,
                DurationTicks = duration.Ticks,
                NotifyAtStart = notify.Checked
            };
            if (useFinish.Checked && (duration < TimeSpan.FromSeconds(1) || duration > Countdown.Maximum))
                next.DurationTicks = next.PlannedDurationTicks;
            return next;
        }

        void Accept()
        {
            if (ReadSchedule())
                DialogResult = DialogResult.OK;
        }

        internal bool ReadSchedule()
        {
            if (!IsRepeating)
            {
                Result = null;
                return true;
            }
            int mask = CurrentMask();
            var next = BuildCandidateRule(mask);
            if (!next.IsValid())
            {
                error.Text = mask == 0 ? "Choose at least one day." : "Enter a duration from 1 second to 1,000,000 days.";
                return false;
            }
            Result = next;
            return true;
        }
    }
}
